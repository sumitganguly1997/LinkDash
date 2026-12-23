const $=id=>document.getElementById(id);
let links,days;
function reset(){
 links=[['portfolio','https://example.com/portfolio',87],['spring-launch','https://example.com/launch',62],['newsletter','https://example.com/news',35]].map(([code,url,n])=>({code,url,n}));
 days=[13,26,17,35,24,42,27];
 $('create').reset();render()
}
function add(parent,tag,text){
 const node=document.createElement(tag);node.textContent=text;parent.append(node);return node
}
function render(){
 $('total').textContent=links.reduce((sum,l)=>sum+l.n,0);
 $('count').textContent=links.length+' links created';
 $('chart').replaceChildren();$('rows').replaceChildren();
 days.forEach((n,i)=>{
 const col=add($('chart'),'div',n);
 add(col,'i','').style.height=(100*n/Math.max(...days))+'px';
 col.append(new Date(Date.now()-(6-i)*86400000).toISOString().slice(5,10))
 });
 links.forEach(l=>{
 const row=add($('rows'),'article',''),info=add(row,'div','');
 add(info,'span','/r/'+l.code);add(info,'p',l.url).title=l.url;
 const expired=l.end && l.end<=Date.now();
 if(l.end)add(info,'small',expired?'Expired':'Expires '+new Date(l.end).toISOString().slice(0,16).replace('T',' ')+' UTC');
 add(row,'strong',l.n+(l.n===1?' click':' clicks'));
 const b=add(row,'button','Simulate click');b.disabled=!!expired;
 b.onclick=()=>{
 if(l.end&&l.end<=Date.now()){render();return}
 l.n++;days[6]++;render();$('msg').textContent='Click recorded for /r/'+l.code+'. The live app would redirect to '+l.url
 }
 })
}
$('create').onsubmit=e=>{
 e.preventDefault();
 const url=$('dest').value.trim(),code=$('alias').value.trim().toLowerCase()||crypto.randomUUID().slice(0,8);
 const end=$('expiry').value?Date.parse($('expiry').value+'Z'):null;
 const fail=t=>$('msg').textContent=t;
 try{const u=new URL(url);if(!['https:','http:'].includes(u.protocol)||u.username||u.password)throw Error()}catch{return fail('Enter an HTTP or HTTPS address without credentials.')}
 if(!/^[a-z0-9-]{3,32}$/.test(code))return fail('Use 3–32 letters, numbers or hyphens.');
 if(links.some(l=>l.code===code))return fail('That alias is already taken.');
 if(end&&end<=Date.now())return fail('Choose a future UTC time.');
 links.unshift({code,url,n:0,end});render();e.target.reset();$('msg').textContent='Demo link created. Try Simulate click below.'
};
$('reset').onclick=()=>{reset();$('msg').textContent='Sample data restored.'};
reset();setInterval(render,30000)
