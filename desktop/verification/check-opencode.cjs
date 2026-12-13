const http = require("node:http"), fs = require("node:fs"), path = require("node:path"), cp = require("node:child_process");
const lab = __dirname, root = fs.mkdtempSync(path.join(require("node:os").tmpdir(), "opendot-check-"));
const project = path.join(root,"project");fs.mkdirSync(project);
const exe=path.join(lab,"../engine/opencode.exe");
const server=http.createServer((req,res)=>{
 let chunks=""; req.on("data",x=>chunks+=x);req.on("end",()=>{
  if(!req.url.endsWith("/chat/completions")){res.writeHead(404);res.end();return;}
  if(req.headers.authorization!=="Bearer fixture"){res.writeHead(401);res.end();return}
  const body=JSON.parse(chunks);
  if((body.tools||[]).some(tool=>["bash","edit","write","apply_patch","task"].includes(tool.function?.name))){res.writeHead(400);res.end("unreviewed tool enabled");return}
  if(body.model!=="local"){res.writeHead(404);res.end();return}
  if(JSON.stringify(body.messages).includes("LOCAL_FAILURE")){res.writeHead(400,{"content-type":"application/json"});res.end(JSON.stringify({error:{message:"Synthetic request failure"}}));return}
  if(body.messages.some(x=>x.role==="user" && JSON.stringify(x.content).includes("LOCAL_WAIT")))return;
  const result=body.messages.filter(x=>x.role==="user").length>=2?"두 번째 확인":"첫 번째 확인";
  if(!body.stream){res.setHeader("content-type","application/json");res.end(JSON.stringify({id:"test",object:"chat.completion",created:1,model:"local",choices:[{index:0,message:{role:"assistant",content:result},finish_reason:"stop"}]}));return}
  res.setHeader("content-type","text/event-stream");
  for(const [delta,finish_reason] of [[{role:"assistant",content:result},null],[{},"stop"]]){
   res.write("data: "+JSON.stringify({id:"test",object:"chat.completion.chunk",created:1,model:"local",choices:[{index:0,delta,finish_reason}]})+"\n\n");}
  res.end("data: [DONE]\n\n");
 });
});
server.listen(0,"127.0.0.1",()=>{
 const env={...process.env, OPENAI_BASE_URL:"http://127.0.0.1:"+server.address().port+"/v1",OPENAI_MODEL:"local",OPENAI_API_KEY:"fixture", OPENCODE_DISABLE_MODELS_FETCH:"true",OPENCODE_DISABLE_AUTOUPDATE:"true", OPENCODE_TEST_HOME:root, OPENCODE_CONFIG_DIR:path.join(root,"config"), OPENDOT_OPENCODE_EXE:exe, OPENDOT_TEST_DIR:root,OPENDOT_TEST_PROJECT:project};
 for(const key of ["DATA","CONFIG","CACHE","STATE"])env["XDG_"+key+"_HOME"]=path.join(root,key.toLowerCase());

 const child=cp.spawn("powershell.exe",["-NoProfile","-STA","-File",path.join(lab,"check-opencode-ui.ps1")],{cwd:project,env,windowsHide:true});
 child.stdout.pipe(process.stdout);child.stderr.pipe(process.stderr);child.stdin.end();
 const timer=setTimeout(()=>{child.kill();},180000);
 child.on("exit",code=>{clearTimeout(timer);server.close();console.log("test directory",root);process.exitCode=code??1});
});




