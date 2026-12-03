using System;
using System.Collections.Generic;
using System.Net;

namespace Tepi
{
    // Upload page served to the phone, self-contained
    static class TerimaPage
    {
        const string Shell = @"<!doctype html>
<html lang=""@LANG""><head><meta charset=""utf-8""><meta name=""viewport"" content=""width=device-width,initial-scale=1""><meta name=""referrer"" content=""no-referrer""><link rel=""icon"" href=""data:,"">
<title>Tepi</title>
<style>
:root{color-scheme:light dark;--bg:#f2f2f7;--card:#fff;--text:#1c1c1e;--sub:#636366;--line:#d1d1d6;--accent:#0a5fd0;--ok:#1a7f37;--bad:#c62828}
@media (prefers-color-scheme:dark){:root{--bg:#000;--card:#1c1c1e;--text:#f2f2f7;--sub:#aeaeb2;--line:#3a3a3c;--accent:#4c8dff;--ok:#3dd68c;--bad:#ff6b6b}}
*{box-sizing:border-box}
body{margin:0;background:var(--bg);color:var(--text);font:16px/1.45 -apple-system,system-ui,""Segoe UI"",Roboto,sans-serif;-webkit-text-size-adjust:100%}
main{max-width:520px;margin:0 auto;padding:28px 16px 40px}
h1{font-size:22px;line-height:1.25;margin:0 0 6px;overflow-wrap:anywhere}
p{margin:0 0 20px;color:var(--sub);font-size:15px}
.pick{display:block;width:100%;min-height:52px;padding:14px 16px;border-radius:14px;background:var(--accent);color:#fff;font-weight:600;font-size:17px;text-align:center;cursor:pointer;-webkit-user-select:none;user-select:none}
.pick:focus-within{outline:3px solid var(--text);outline-offset:2px}
.pick.off{opacity:.45;pointer-events:none}
input[type=file]{position:absolute;width:1px;height:1px;opacity:0;overflow:hidden}
ul{list-style:none;margin:18px 0 0;padding:0}
li{background:var(--card);border-radius:12px;padding:12px 14px;margin-bottom:8px}
.n{display:flex;gap:10px;justify-content:space-between;align-items:baseline;font-size:15px}
.n b{font-weight:400;overflow:hidden;text-overflow:ellipsis;white-space:nowrap;min-width:0}
.n span{color:var(--sub);flex:none;font-size:13px;font-variant-numeric:tabular-nums}
.bar{height:4px;border-radius:2px;background:var(--line);margin-top:9px;overflow:hidden}
.bar i{display:block;height:100%;width:0;background:var(--accent)}
li.ok .bar i{background:var(--ok)}
li.bad .n span{color:var(--bad)}
#state{margin-top:14px;font-size:15px}
</style></head><body><main>
<h1>@TITLE</h1>
<p>@LINE</p>
<label class=""pick"" id=""pick"">@PICK<input id=""f"" type=""file"" multiple></label>
<ul id=""list""></ul>
<div id=""state"" role=""status"" aria-live=""polite""></div>
</main>
<script>
(function(){
var T=@JSON;
var base=location.pathname.replace(/\/+$/,'');
var input=document.getElementById('f'),pick=document.getElementById('pick'),list=document.getElementById('list'),state=document.getElementById('state');
var busy=false,sent=0;
function size(b){if(b<1024)return b+' B';if(b<1048576)return(b/1024).toFixed(0)+' KB';if(b<1073741824)return(b/1048576).toFixed(1)+' MB';return(b/1073741824).toFixed(2)+' GB';}
function row(f){
var li=document.createElement('li'),n=document.createElement('div'),a=document.createElement('b'),s=document.createElement('span'),bar=document.createElement('div'),i=document.createElement('i');
n.className='n';bar.className='bar';a.textContent=f.name;s.textContent=T.wait;
n.appendChild(a);n.appendChild(s);bar.appendChild(i);li.appendChild(n);li.appendChild(bar);list.appendChild(li);
return {li:li,s:s,i:i};
}
function fail(r,text){r.li.className='bad';r.s.textContent=text;}
function send(q,k){
if(k>=q.length){done();return;}
var f=q[k].f,r=q[k].r;
if(f.size>T.max){fail(r,T.big);send(q,k+1);return;}
var x=new XMLHttpRequest();
x.open('POST',base+'/f?n='+encodeURIComponent(f.name)+'&s='+f.size);
x.setRequestHeader('Content-Type','application/octet-stream');
x.upload.onprogress=function(e){if(!e.lengthComputable||!e.total)return;var p=Math.floor(e.loaded/e.total*100);r.i.style.width=p+'%';r.s.textContent=p+'%';};
x.onload=function(){
if(x.status==200){r.li.className='ok';r.i.style.width='100%';r.s.textContent=T.ok;sent++;send(q,k+1);return;}
if(x.status==404){for(var j=k;j<q.length;j++)fail(q[j].r,T.gone);end(true);return;}
fail(r,x.status==413?T.big:x.status==429?T.many:x.status==507?T.disk:T.fail);send(q,k+1);
};
x.onerror=function(){fail(r,T.fail);send(q,k+1);};
x.send(f);
}
function end(shut){
busy=false;
state.textContent=T.sent.replace('{0}',sent)+(shut?' '+T.closed:'');
if(shut){input.disabled=true;pick.className='pick off';}else{input.disabled=false;pick.className='pick';}
}
function done(){
var x=new XMLHttpRequest();
x.open('POST',base+'/done');
x.onload=function(){var open=false;try{open=JSON.parse(x.responseText).open===true;}catch(e){}end(x.status!=200||!open);};
x.onerror=function(){end(false);};
x.send();
}
input.onchange=function(){
if(busy||!input.files||!input.files.length)return;
busy=true;input.disabled=true;pick.className='pick off';state.textContent='';
var q=[];for(var i=0;i<input.files.length;i++)q.push({f:input.files[i],r:row(input.files[i])});
input.value='';
send(q,0);
};
})();
</script></body></html>";

        public static string Html(bool english, long fileMax)
        {
            var t = new Dictionary<string, object>
            {
                { "max", fileMax }, { "wait", Lang.T("Menunggu") }, { "ok", Lang.T("Terkirim") }, { "big", Lang.T("Terlalu besar") },
                { "many", Lang.T("Batas jumlah berkas") }, { "disk", Lang.T("Disk laptop penuh") }, { "gone", Lang.T("Sesi berakhir") },
                { "fail", Lang.T("Gagal") }, { "sent", Lang.T("{0} berkas terkirim.") }, { "closed", Lang.T("Laptop sudah menutup sesi ini.") },
            };
            return Shell.Replace("@LANG", english ? "en" : "id")
                .Replace("@TITLE", WebUtility.HtmlEncode(Lang.F("Kirim ke {0}", Environment.MachineName)))
                .Replace("@LINE", WebUtility.HtmlEncode(Lang.F("Berkas masuk ke laptop dan Rak Tepi. Paling besar {0} per berkas.", Fmt.Bytes(fileMax))))
                .Replace("@PICK", WebUtility.HtmlEncode(Lang.T("Pilih berkas")))
                .Replace("@JSON", Json.Encode(t));
        }
    }
}
