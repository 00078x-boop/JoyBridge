#define WIN32_LEAN_AND_MEAN
#define NOMINMAX
#include <windows.h>
#include <cwchar>
#pragma comment(lib, "user32.lib")
#include "vise_game.hpp"

// Only publish a pose to a local, explicitly armed companion. Never change the save.
namespace {
struct Packet {
    volatile LONG heartbeat, grab, sequence;
    DWORD timestamp, scenario;
    vise::Vec3 player, eye, angles;
    float fov;
    volatile LONG emuPid, emuWindow, focusRequest;
};
static_assert(sizeof(Packet)==72);
vise::Host host;
vise_handle_t token{};
HANDLE mapping{};
Packet *msg{};
DWORD nextCheck{}, lastPose{};
bool isolated{};
bool hadHint{};
char prior[64]{};
void controllerFocus(bool off){
    if(isolated==off)return;
    auto library=GetModuleHandleW(L"SDL3.dll");
    if(!library)return;
    auto set=reinterpret_cast<bool(__cdecl*)(const char*,const char*,int)>(GetProcAddress(library,"SDL_SetHintWithPriority"));
    auto get=reinterpret_cast<const char*(__cdecl*)(const char*)>(GetProcAddress(library,"SDL_GetHint"));
    auto clear=reinterpret_cast<bool(__cdecl*)(const char*)>(GetProcAddress(library,"SDL_ResetHint"));
    if(!set||!get||!clear)return;
    constexpr char key[]="SDL_JOYSTICK_ALLOW_BACKGROUND_EVENTS";
    if(off){
       const char *old=get(key);hadHint=old!=nullptr;
       if(old)strncpy_s(prior,old,_TRUNCATE);
       isolated=set(key,"0",2);
    }else{
       if(hadHint)set(key,prior,2);else clear(key);
       isolated=false;
    }
}
void resetLink(){
    controllerFocus(false);
    if(msg) UnmapViewOfFile(msg);
    if(mapping) CloseHandle(mapping);
    msg=nullptr; mapping=nullptr;
}
// The foreground game can hand off to the requested PCSX2 render window.
// Consume one short-lived request, never switch away from another app.
void focusShadow(DWORD now) {
    const LONG request=InterlockedExchange(&msg->focusRequest,0);
    if(!request || DWORD(now-DWORD(request))>350 || msg->grab!=1)return;
    const DWORD pid=DWORD(msg->emuPid);
    const HWND w=static_cast<HWND>(LongToHandle(msg->emuWindow));
    DWORD fgPid=0,owner=0;
    GetWindowThreadProcessId(GetForegroundWindow(),&fgPid);
    GetWindowThreadProcessId(w,&owner);
    if(fgPid!=GetCurrentProcessId() || !pid || owner!=pid || pid==fgPid ||
       !IsWindowVisible(w) || !IsWindowEnabled(w) || GetAncestor(w,GA_ROOT)!=w)return;
    HANDLE proc=OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION,FALSE,pid);
    if(!proc)return;
    wchar_t file[2048]{},title[512]{};
    DWORD len=DWORD(_countof(file));
    const BOOL found=QueryFullProcessImageNameW(proc,0,file,&len);
    CloseHandle(proc);
    const auto name=found?std::wcsrchr(file,L'\\'):nullptr;
    if(!name || _wcsicmp(name+1,L"pcsx2-qt.exe")!=0)return;
    if(!GetWindowTextW(w,title,_countof(title)) || !std::wcsstr(title,L"Colossus"))return;
    GetWindowThreadProcessId(GetForegroundWindow(),&fgPid);
    if(fgPid!=GetCurrentProcessId() || msg->grab!=1)return;
    if(IsIconic(w)) ShowWindowAsync(w,SW_RESTORE);
    SetForegroundWindow(w);
}
void VISE_CALL tick(void*, double) {
    DWORD now=GetTickCount();
    if(!msg) {
        if(nextCheck && DWORD(now-nextCheck)<1000) return;
        nextCheck=now;
        wchar_t name[96];
        swprintf_s(name,L"Local\\ConsolePS2_v2_%lu",GetCurrentProcessId());
        mapping=OpenFileMappingW(FILE_MAP_WRITE,FALSE,name);
        if(!mapping) return;
        msg=static_cast<Packet*>(MapViewOfFile(mapping,FILE_MAP_WRITE,0,0,sizeof(Packet)));
        if(!msg){resetLink();return;}
    }
    if(DWORD(now-DWORD(msg->heartbeat))>750){resetLink();return;}
    vise::game::NativeInvoker inv(host);
    if(!inv.ready()) return;
    using namespace vise::natives;
    const LONG mode=msg->grab;
    if(msg->focusRequest)focusShadow(now);
    controllerFocus(mode==1);
    if(mode==7)InterlockedCompareExchange(&msg->grab,8,7);
    if(mode==4&&InterlockedCompareExchange(&msg->grab,0,4)==4){
        inv.call<bool>(PAD::SET_CONTROL_VALUE_NEXT_FRAME,2,vise::game::joaat32("INPUT_FRONTEND_CANCEL"),1.f);
    }
    if(mode==2){
        for(int group:{0,2})for(auto key:{"INPUT_GAME_MENU_ACCEPT","INPUT_FRONTEND_ACCEPT","INPUT_CONTEXT","INPUT_PHONE_SELECT"})
            inv.call<void>(PAD::DISABLE_CONTROL_ACTION,group,vise::game::joaat32(key),true);
    }
    if(mode==1) {
        constexpr const char* controls[]={"INPUT_GAME_MENU_UP","INPUT_GAME_MENU_DOWN",
          "INPUT_GAME_MENU_LEFT","INPUT_GAME_MENU_RIGHT","INPUT_GAME_MENU_ACCEPT",
          "INPUT_GAME_MENU_CANCEL","INPUT_GAME_MENU_OPTION","INPUT_FRONTEND_UP",
          "INPUT_FRONTEND_DOWN","INPUT_FRONTEND_LEFT","INPUT_FRONTEND_RIGHT",
          "INPUT_FRONTEND_ACCEPT","INPUT_FRONTEND_CANCEL","INPUT_CONTEXT","INPUT_PHONE",
          "INPUT_JUMP","INPUT_SPRINT","INPUT_ENTER","INPUT_ATTACK","INPUT_AIM",
          "INPUT_MOVE_LR","INPUT_MOVE_UD","INPUT_LOOK_LR","INPUT_LOOK_UD","INPUT_COVER",
          "INPUT_FRONTEND_PAUSE","INPUT_FRONTEND_PAUSE_ALTERNATE","INPUT_FRONTEND_SELECT",
          "INPUT_FRONTEND_X","INPUT_FRONTEND_Y","INPUT_FRONTEND_LB","INPUT_FRONTEND_RB",
          "INPUT_FRONTEND_LT","INPUT_FRONTEND_RT","INPUT_FRONTEND_AXIS_X","INPUT_FRONTEND_AXIS_Y",
          "INPUT_FRONTEND_RIGHT_AXIS_X","INPUT_FRONTEND_RIGHT_AXIS_Y","INPUT_PAUSE_MENU",
          "INPUT_PAUSE","INPUT_PAUSE_ALTERNATE","INPUT_GAME_MENU_PAUSE","INPUT_GAME_MENU_START",
          "INPUT_GAME_MENU_SELECT","INPUT_GAME_MENU_BACK","INPUT_PHONE_SELECT","INPUT_PHONE_CANCEL",
          "INPUT_MELEE_ATTACK_LIGHT","INPUT_MELEE_ATTACK_HEAVY","INPUT_WEAPON_WHEEL_UD",
          "INPUT_WEAPON_WHEEL_LR","INPUT_SELECT_WEAPON","INPUT_NEXT_CAMERA","INPUT_RELOAD"};
        for(int group:{0,1,2}) for(auto c:controls)
            inv.call<void>(PAD::DISABLE_CONTROL_ACTION,group,vise::game::joaat32(c),true);
    }
    if(DWORD(now-lastPose)<100) return;
    lastPose=now;
    auto ped=vise::game::Player::local(inv).ped();
    if(!ped.valid()) return;
    auto pos=ped.coords();
    auto eye=inv.call<vise::Vec3>(CAMERA::GET_FINAL_RENDERED_CAM_COORD);
    auto rot=inv.call<vise::Vec3>(CAMERA::GET_FINAL_RENDERED_CAM_ROT,2);
    auto fov=inv.call<float>(CAMERA::GET_FINAL_RENDERED_CAM_FOV);
    DWORD scene=0;
    if(inv.call<bool>(PED::IS_PED_USING_ANY_SCENARIO,ped.handle()))
        scene=inv.call<uint32_t>(TASK::_GET_SCENARIO_TYPE_OF_POINT_PED_IS_USING,ped.handle());
    InterlockedIncrement(&msg->sequence);
    msg->player=pos; msg->eye=eye; msg->angles=rot; msg->fov=fov;
    msg->scenario=scene; msg->timestamp=now;
    InterlockedIncrement(&msg->sequence);
}
}
VISE_PLUGIN_ENTRY(const vise_host_api_v1* api, vise_plugin_info_v1* info){
    vise::Host h(api);
    auto rc=h.check(); if(rc!=VISE_OK) return rc;
    if(!h.has_capability("script_tick")||!h.has_capability("natives"))return VISE_ERR_NOT_SUPPORTED;
    rc=vise::fill_info(info,"ConsolePS2","0.2.2","PDA_3D");
    if(rc!=VISE_OK)return rc;
    host=h;
    return h.register_tick(&tick,nullptr,&token);
}
VISE_PLUGIN_SHUTDOWN(const vise_host_api_v1* api){
    if(host && host.get()==api && vise_handle_valid(token))host.unregister_tick(token);
    resetLink(); host=vise::Host{};
}
