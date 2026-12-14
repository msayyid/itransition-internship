[,,k='',...w]=process.argv
function lcs(){let a,e,s
for(a=k.length;a;a--){for(e=0;e+a<=k.length;e++){s=k.slice(e,e+a)
if(w.every(n=>n.includes(s)))return s}}return''}console.log(lcs())