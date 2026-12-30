param(
    [ValidateSet('Setup','Blender','Unity','Check')][string]$Task='Check',
    [string]$Blender='C:\Program Files\Blender Foundation\Blender 3.6\blender.exe'
)
$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$lab=Join-Path $root 'Logs/AnimationLab'
$env:DISABLE_TELEMETRY='1'
$env:MCP_DISABLE_TELEMETRY='1'
$env:UNITY_MCP_DISABLE_TELEMETRY='1'
$env:BLENDER_MCP_DISABLE_TELEMETRY='1'
$env:UV_CACHE_DIR="$lab\uv-cache"
$env:UV_PYTHON_INSTALL_DIR="$lab\py"
$uv="$lab\deps\bin\uv.exe"
$env:PATH="$lab\deps\bin;$env:PATH"
function Assert-ToolSucceeded { if($LASTEXITCODE -ne 0){throw "Command failed with exit $LASTEXITCODE"} }
function Get-ReviewSource([string]$folder,[string]$repo,[string]$hash){
    $dest=Join-Path $lab $folder
    if(!(Test-Path $dest)){
        git init --quiet $dest
        Assert-ToolSucceeded
        git -C $dest remote add origin "https://github.com/$repo.git"
        Assert-ToolSucceeded
        git -C $dest fetch --depth 1 origin $hash
        Assert-ToolSucceeded
        git -C $dest checkout --quiet --detach FETCH_HEAD
        Assert-ToolSucceeded
    }
    if((git -C $dest rev-parse HEAD) -ne $hash){throw "Unexpected local revision in $dest"}
}
switch($Task){
    'Setup' {
        New-Item -ItemType Directory -Force $lab | Out-Null
        if(!(Test-Path $uv)){
            python -m pip install --target "$lab\deps" 'uv==0.14.0'
            Assert-ToolSucceeded
        }
        Get-ReviewSource 'coplay' 'CoplayDev/unity-mcp' 'a2918e7255010d5dfa7ce0dfc149f4411635f228'
        Get-ReviewSource 'ahujasid' 'ahujasid/blender-mcp' 'b4b723bbe1f26c3c24ac14802c31eabddc50b0d9'
        foreach($pair in @('unity coplay/Server','blender ahujasid')){
            $target,$src=$pair.Split(' ')
            $py="$lab\$target\Scripts\python.exe"
            if(!(Test-Path $py)){
                & $uv venv --python 3.12 "$lab\$target"
                Assert-ToolSucceeded
            }
            & $uv pip install --python $py "$lab\$src" pillow imageio-ffmpeg
            Assert-ToolSucceeded
        }
        if(!(Test-Path "$lab\FPS_ARMS.fbx")){Copy-Item -LiteralPath "$root\Assets\Models\FPS_ARMS.fbx" -Destination $lab}
    }
    'Blender' {
        if(Get-NetTCPConnection -LocalPort 19876 -State Listen -ErrorAction SilentlyContinue){throw 'Port 19876 already in use'}
        Start-Process -FilePath $Blender -WindowStyle Hidden -ArgumentList "--factory-startup --disable-autoexec --python `"$PSScriptRoot\blender_start.py`"" -PassThru
    }
    'Unity' {
        if(Test-Path "$root\Temp\UnityLockfile"){throw 'Transfer is already open'}
        $version=((Get-Content "$root\ProjectSettings\ProjectVersion.txt" -First 1) -split ' ')[1]
        $exe="C:\Program Files\Unity\Hub\Editor\$version\Editor\Unity.exe"
        Start-Process -FilePath $exe -WindowStyle Normal -ArgumentList "-projectPath `"$root`" -executeMethod MCPForUnity.Editor.McpCiBoot.StartStdioForCi -force-d3d11" -PassThru
    }
    'Check' {
        foreach($service in 'unity','blender'){
            & "$lab\unity\Scripts\python.exe" "$PSScriptRoot\local_mcp.py" $service
            Assert-ToolSucceeded
        }
    }
}
