window.render=(s,dispatch)=>{
  const root=document.getElementById("app");
  const turn=Number(s.turn);
  const drought=turn%3===0;
  const harvest=drought?4:7;
  const el=(tag,text,style)=>{const e=document.createElement(tag);if(text!==undefined)e.textContent=text;if(style)e.style.cssText=style;return e;};
  root.textContent="";
  const art=el("article");
  const stats=el("section");
  for(const [label,val] of [["Tur",turn+"/8"],["Erzak",Number(s.food)],["Altın",Number(s.gold)],["Set",Number(s.walls)+"/3"]]){
    const sp=el("span",label);
    sp.append(el("b",String(val)));
    stats.append(sp);
  }
  art.append(stats);
  root.append(art);
  root.append(el("p",String(s.message)));
  if(s.end)return;
  const info=el("div");
  info.setAttribute("aria-live","polite");
  if(drought){
    const warn=el("p","Kuraklık! Hasat 3 erzak azalacak.","min-height:0;margin:0 0 8px;padding:10px 14px;border-radius:8px;background:#7a3b1d;color:#ffe1aa;font-weight:bold;border:1px solid #c9773f");
    warn.setAttribute("role","alert");
    info.append(warn);
  }
  info.append(el("p","Bu turun hasat tahmini: "+harvest+" erzak (tüketim sonrası net +"+(harvest-3)+").","min-height:0;margin:0 0 14px;color:#9ad6ca"));
  root.append(info);
  const row=el("section");
  for(const [a,label] of [["farm","Hasat +"+harvest+" erzak"],["trade","Ticaret +3 altın"],["build","Set kur −3 altın"]]){
    const b=el("button",label);
    b.disabled=a==="build" && (s.gold<3 || s.walls>=3);
    b.onclick=()=>dispatch(a);
    row.append(b);
  }
  root.append(row);
  const foot=el("p");
  foot.append(el("small","Her tur 3 erzak tüketilir. Her üçüncü turda (3 ve 6) kuraklık hasadı 3 azaltır. Erzak sıfırın altına düşerse kaybedersin."));
  root.append(foot);
};

