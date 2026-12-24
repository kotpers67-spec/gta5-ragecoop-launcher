using System.Net;
using System.Net.Http;
using System.Text.Json;
using GTA5RageCoopLauncher.Services;
static void Check(bool v,string label) { if(!v) throw new Exception(label); }
var path = Path.Combine(Path.GetTempPath(), "hdb-gta-first-run-test-"+Guid.NewGuid().ToString("N")+".json");
const string endpoint="https://test.invalid/v1/events";
try {
 var handler=new Handler();
 using var first=new DiagnosticTelemetry(path,endpoint,"2.1.0",handler);
 first.Start();first.Error();await Task.Delay(20);
 Check(first.Decision==TelemetryDecision.Unknown && !first.Enabled && !File.Exists(path) && handler.Events.Count==0,"default off");
 first.SetEnabled(false); Check(first.Decision==TelemetryDecision.Declined && !first.Enabled,"decline");
 using(var doc=JsonDocument.Parse(File.ReadAllText(path))) {
  var d=doc.RootElement;Check(d.GetProperty("Endpoint").GetString()==endpoint && d.GetProperty("Decision").GetString()=="declined" && !d.TryGetProperty("Installation",out _),"refusal stores no ID");
 }
 using var refused=new DiagnosticTelemetry(path,endpoint,"2.1.0",handler);
 refused.Start();refused.Error();await Task.Delay(20);Check(refused.Decision==TelemetryDecision.Declined && handler.Events.Count==0,"refusal persists");
 using var changed=new DiagnosticTelemetry(path,"https://other.invalid/v1/events","2.1.0",handler);
 Check(changed.Decision==TelemetryDecision.Unknown && !changed.Enabled,"endpoint scope");
 Check(refused.SetEnabled(true) && refused.Decision==TelemetryDecision.Accepted,"accept");
 await Task.Delay(30);Check(handler.Events.Count==1,"startup");
 var accepted=JsonDocument.Parse(handler.Events[0]).RootElement;Check(accepted.EnumerateObject().Count()==6 && accepted.GetProperty("consent").GetBoolean(),"payload");
 var id=accepted.GetProperty("install_id").GetString();
 using var resumed=new DiagnosticTelemetry(path,endpoint,"2.1.0",handler);
 Check(resumed.Decision==TelemetryDecision.Accepted,"accepted persisted");resumed.Start();await Task.Delay(30);
 Check(handler.Events.Count==2 && JsonDocument.Parse(handler.Events[1]).RootElement.GetProperty("install_id").GetString()==id,"same ID resumes");
 resumed.SetEnabled(false);resumed.Error();await Task.Delay(20);Check(handler.Events.Count==2&&resumed.Decision==TelemetryDecision.Declined,"optout");
 using(var doc=JsonDocument.Parse(File.ReadAllText(path))) Check(!doc.RootElement.TryGetProperty("Installation",out _),"optout removes ID");
 Check(ReleaseChecker.ReadNewerVersion("{\"tag_name\":\"v2.1.2\",\"draft\":false,\"prerelease\":false}","2.1.1")=="2.1.2","newer release");
 Check(ReleaseChecker.ReadNewerVersion("{\"tag_name\":\"v2.1.0\",\"draft\":false,\"prerelease\":false}","2.1.1")==null,"no downgrade");
 Check(ReleaseChecker.ReadNewerVersion("{\"tag_name\":\"v2.2.0-rc\",\"draft\":false,\"prerelease\":true}","2.1.1")==null,"skip prerelease");
 Console.WriteLine("PASS first-run default-off, explicit refusal persisted without ID, endpoint scope, accept/resume, optout; fake HTTP only");
}finally {if(File.Exists(path))File.Delete(path);}
class Handler:HttpMessageHandler {
 public List<string> Events=new();
 protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage req,CancellationToken cancel) {
  Events.Add(await req.Content!.ReadAsStringAsync(cancel));return new HttpResponseMessage(HttpStatusCode.NoContent);
 }
}