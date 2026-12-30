import asyncio,os,sys,json,pathlib,base64
from mcp import ClientSession,StdioServerParameters
from mcp.client.stdio import stdio_client
lab=pathlib.Path(__file__).resolve().parents[2]/"Logs"/"AnimationLab"
os.chdir(lab)
target=sys.argv[1]
assert target in ("blender","unity")
env=dict({k:v for k,v in os.environ.items() if k.upper() in {"PATH","SYSTEMROOT","TEMP","TMP","APPDATA","LOCALAPPDATA","USERPROFILE","HOMEDRIVE","HOMEPATH","PROGRAMFILES","COMSPEC"}},DISABLE_TELEMETRY="1",MCP_DISABLE_TELEMETRY="1",UNITY_MCP_DISABLE_TELEMETRY="1",BLENDER_MCP_DISABLE_TELEMETRY="1",BLENDER_HOST="127.0.0.1",BLENDER_PORT="19876",UNITY_MCP_DEFAULT_INSTANCE=os.environ.get("TRANSFER_INSTANCE","Transfer"),UNITY_MCP_TRANSPORT="stdio",UNITY_MCP_DISABLE_FOCUS_NUDGE="1",PYTHONUTF8="1")
async def run():
    params=StdioServerParameters(command=str(lab/target/"Scripts"/("mcp-for-"+target+".exe")),env=env)
    failed=False
    with open(target+"-mcp.log","a",encoding="utf8") as err:
        async with stdio_client(params,errlog=err) as (r,w), ClientSession(r,w) as s:
            info=await s.initialize()
            print(info.serverInfo.name,info.serverInfo.version,flush=True)
            if len(sys.argv)>2:
                with open(sys.argv[2],encoding="utf-8-sig") as fp:
                    commands=json.load(fp)
            elif target=="unity":
                commands=[["get","mcpforunity://project/info","project"],["manage_tools",{"action":"activate","group":"animation"},"animation"],["manage_tools",{"action":"activate","group":"testing"},"testing"],["manage_scene",{"action":"get_active"},"scene"]]
            else:
                commands=[["get_scene_info",{},"sceneB"]]
            if target=="unity":
                project=json.loads((await s.read_resource("mcpforunity://project/info")).contents[0].text)["data"]
                if pathlib.Path(project["projectRoot"]).resolve()!=lab.parents[1]:
                    raise RuntimeError("Wrong Unity project. Set TRANSFER_INSTANCE to the exact project ID.")
            for cmd,arg,label in commands:
                assert label.replace("-","").replace("_","").isalnum()
                if cmd=="list":
                    tools=(await s.list_tools()).tools
                    result={t.name:t.inputSchema for t in tools}
                    result["RESOURCES"]=[str(x.uri) for x in (await s.list_resources()).resources]
                    print(list(result),result["RESOURCES"])
                elif cmd=="get":
                    result=[c.text for c in (await s.read_resource(arg)).contents]
                else:
                    if cmd=="exec":
                        cmd="execute_blender_code"
                        arg={"code":(pathlib.Path(__file__).resolve().parent/arg).read_text(encoding="utf8")}
                    resp=await s.call_tool(cmd,arg)
                    result=[]
                    for c in resp.content:
                        if c.type=="image":
                            pathlib.Path(label+".png").write_bytes(base64.b64decode(c.data))
                            result.append("image "+label)
                        elif c.type=="text":
                            try: result.append(json.loads(c.text))
                            except: result.append(c.text)
                    if resp.isError or any(isinstance(x,dict) and x.get("success") is False for x in result):
                        failed=True
                        print("MCP ERROR")
                pathlib.Path(label+".json").write_text(json.dumps(result,indent=2),encoding="utf8")
                if cmd!="list": print(label,str(result)[:440],flush=True)
                if failed: break
            await asyncio.sleep(.35)
    if failed: raise RuntimeError("Check the labelled result and server log")
asyncio.run(run())
