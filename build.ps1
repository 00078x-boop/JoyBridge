param(
 [Parameter(Mandatory=$true)][string]$Sdk,
 [Parameter(Mandatory=$true)][string]$TexturesRepo,
 [string]$VisualStudio="$env:ProgramFiles\Microsoft Visual Studio\2022\Community"
)
$ErrorActionPreference='Stop'
$Sdk=(Resolve-Path -LiteralPath $Sdk).Path
$TexturesRepo=(Resolve-Path -LiteralPath $TexturesRepo).Path
Import-Module "$VisualStudio\Common7\Tools\Microsoft.VisualStudio.DevShell.dll"
Enter-VsDevShell -VsInstallPath $VisualStudio -SkipAutomaticLocation -DevCmdArguments '-arch=x64 -host_arch=x64' | Out-Null
Push-Location $PSScriptRoot
try {
 $csc="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
 $a="$TexturesRepo\plugins\vise-textures\src"
 if(!(Test-Path "$Sdk\sdk\include\vise_game.hpp") -or !(Test-Path "$a\plugin_entry.cpp")){throw 'Faltam fontes do VISE.'}
 foreach($n in 'out','release'){if(!(Test-Path $n)){New-Item $n -ItemType Directory|Out-Null}}
 $dest=Join-Path $PWD ('release\JoyBridge-'+[Guid]::NewGuid().ToString('N').Substring(0,8))
 New-Item "$dest\assets","$dest\components" -ItemType Directory|Out-Null
 function Assert-Compile([string]$label){if($LASTEXITCODE -ne 0){throw $label}}
 & cl.exe /nologo /std:c++20 /utf-8 /EHsc /O2 /MT /LD /I"$Sdk\sdk\include" /Fo:out\bridge.obj /Fe:out\ConsolePS2.asi src\bridge.cpp /link /OUT:out\ConsolePS2.asi
 Assert-Compile 'Ponte'
 & cl.exe /nologo /std:c++20 /utf-8 /EHsc /O2 /MT /I"$Sdk\sdk\include" /Fo:out\host.obj /Fe:out\host.exe tests\host.cpp
 Assert-Compile 'Host'
 & .\out\host.exe
 Assert-Compile 'Teste VISE'
 # JoyBridge installs in <game>\vodka. Apply the layout change to a build copy only.
 $runtime=[IO.File]::ReadAllText("$a\runtime.cpp")
 $anchor='    const std::filesystem::path from_exe = exe_dir();'
 if($runtime.IndexOf($anchor) -lt 0 -or $runtime.IndexOf($anchor) -ne $runtime.LastIndexOf($anchor)){throw 'Versão de runtime.cpp incompatível.'}
 $layout=@'
    const std::filesystem::path from_exe = exe_dir();
    if (from_exe.has_parent_path()) {
        const auto root = from_exe.parent_path();
        std::error_code ec;
        if (has_game_data(root) && std::filesystem::is_regular_file(
                root / L"data" / L"ttdb" / L"ui" / L"ttdb_ui.ttpf", ec)) {
            return root;
        }
    }
'@
 [IO.File]::WriteAllText("$PWD\out\runtime.cpp",$runtime.Replace($anchor,$layout))
 & cl.exe /nologo /std:c++20 /utf-8 /EHsc /O2 /MT /LD /I"$Sdk\sdk\include" /I"$a" /DUNICODE /D_UNICODE /DWIN32_LEAN_AND_MEAN /DNOMINMAX /Fo:out\ /Fe:out\vise-textures.asi "$a\plugin_entry.cpp" "$a\dgtex.cpp" "$a\planner.cpp" "$a\pool_io.cpp" "out\runtime.cpp" /link /OUT:out\vise-textures.asi
 Assert-Compile 'VISE Textures'
 & cl.exe /nologo /std:c++20 /utf-8 /EHsc /O2 /MT /I"$Sdk\sdk\include" /I"$a" /DUNICODE /D_UNICODE /DWIN32_LEAN_AND_MEAN /DNOMINMAX /Fo:out\ /Fe:out\texture-tests.exe "$TexturesRepo\plugins\vise-textures\tests\texture_tests.cpp" "$a\dgtex.cpp" "$a\planner.cpp" "$a\pool_io.cpp"
 Assert-Compile 'Texturas'
 & .\out\texture-tests.exe
 Assert-Compile 'Teste de texturas'
 $files=@('Platform','Textures','Cover','Session','Profile','Install','Setup','Program')|ForEach-Object {"src\$_.cs"}
 & $csc /nologo /codepage:65001 /define:INSTALL /platform:x64 /target:winexe /optimize+ /out:"$dest\JoyBridge.exe" /r:System.Windows.Forms.dll /r:System.Drawing.dll $files
 Assert-Compile 'Assistente'
 & $csc /nologo /codepage:65001 /define:INSTALL /main:Checks /platform:x64 /target:exe /optimize+ /out:out\Checks.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll $files tests\Checks.cs
 Assert-Compile 'Testes'
 & .\out\Checks.exe (Join-Path $PWD ("out\test-"+[Guid]::NewGuid()))
 Assert-Compile 'Validação'
 Copy-Item -LiteralPath 'out\ConsolePS2.asi','out\vise-textures.asi' -Destination "$dest\components"
 Copy-Item -LiteralPath 'assets\paisagem.png' -Destination "$dest\assets"
 Copy-Item -LiteralPath 'LICENSE-VISE.txt','README.md','SOURCES.md' -Destination $dest
 Write-Output $dest
} finally {Pop-Location}
