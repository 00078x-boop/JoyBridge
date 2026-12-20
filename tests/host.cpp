#define WIN32_LEAN_AND_MEAN
#include <windows.h>
#include "vise_game.hpp"
#include <cassert>
#include <cstdio>
static vise_tick_fn callback;
static int blocks, calls;
static vise_status_t VISE_CALL fake(void*, uint64_t hash,vise_native_ctx_v1* ctx){
    using namespace vise::natives;
    ++calls;
    ctx->return_count=1;
    if(hash==PLAYER::GET_PLAYER_PED){
        ctx->returns[0]=1;ctx->returns[1]=0;ctx->return_count=2;
    }else if(hash==CAMERA::GET_FINAL_RENDERED_CAM_COORD||hash==CAMERA::GET_FINAL_RENDERED_CAM_ROT||hash==ENTITY::GET_ENTITY_COORDS){
        ctx->return_count=3;
        for(int i=0;i<3;i++)ctx->returns[i]=std::bit_cast<uint32_t>(float(i+2));
    }else if(hash==CAMERA::GET_FINAL_RENDERED_CAM_FOV)ctx->returns[0]=std::bit_cast<uint32_t>(50.f);
    else if(hash==PAD::DISABLE_CONTROL_ACTION){++blocks;ctx->return_count=0;}
    else if(hash==PED::IS_PED_USING_ANY_SCENARIO)ctx->returns[0]=1;
    else if(hash==TASK::_GET_SCENARIO_TYPE_OF_POINT_PED_IS_USING)ctx->returns[0]=888;
    else return VISE_ERR_NOT_SUPPORTED;
    return VISE_OK;
}
int main(){
    auto lib=LoadLibraryW(L".\\out\\ConsolePS2.asi");assert(lib);
    auto init=reinterpret_cast<vise_plugin_entry_fn>(GetProcAddress(lib,"vise_plugin_init"));
    auto stop=reinterpret_cast<vise_plugin_shutdown_fn>(GetProcAddress(lib,"vise_plugin_shutdown"));
    assert(init&&stop);
    vise_host_api_v1 api{};
    api.size=sizeof(api);api.abi_major=VISE_ABI_MAJOR;api.abi_minor=VISE_ABI_MINOR;
    api.query_capability=[](void*,vise_str_view_t,int32_t* yes){*yes=1;return VISE_OK;};
    api.register_tick=[](void*,vise_tick_fn cb,void*,vise_handle_t* h){callback=cb;*h={1,1};return VISE_OK;};
    api.unregister_tick=[](void*,vise_handle_t){callback=nullptr;return VISE_OK;};
    api.invoke_native=fake;
    vise_plugin_info_v1 info{};info.size=sizeof(info);
    assert(init(&api,&info)==VISE_OK&&callback);
    callback(nullptr,.016);assert(calls==0);
    wchar_t name[96];swprintf_s(name,L"Local\\ConsolePS2_v2_%lu",GetCurrentProcessId());
    HANDLE mapping=CreateFileMappingW(INVALID_HANDLE_VALUE,nullptr,PAGE_READWRITE,0,72,name);
    assert(mapping);
    auto buf=(DWORD*)MapViewOfFile(mapping,FILE_MAP_WRITE,0,0,72);assert(buf);
    Sleep(1050);
    buf[0]=GetTickCount();callback(nullptr,.016);
    if(buf[2]!=2||buf[4]!=888||buf[5]!=std::bit_cast<uint32_t>(2.f)||buf[14]!=std::bit_cast<uint32_t>(50.f)||blocks!=0)return 5;
    buf[17]=GetTickCount();callback(nullptr,.016);if(buf[17]!=0)return 6;
    buf[1]=1;buf[17]=GetTickCount()-500;callback(nullptr,.016);assert(blocks>0);
    if(buf[17]!=0)return 7;
    buf[15]=GetCurrentProcessId();buf[16]=0;buf[17]=GetTickCount();callback(nullptr,.016);
    if(buf[17]!=0)return 8;
    int total=blocks;buf[0]=GetTickCount()-800;callback(nullptr,.016);assert(total==blocks);
    stop(&api);assert(!callback);
    UnmapViewOfFile(buf);CloseHandle(mapping);FreeLibrary(lib);
    puts("OK: VISE simulado, inatividade, pose, contexto, comandos, perda do auxiliar e descarga.");
}
