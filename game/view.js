window.render=(s,dispatch)=>{
  const root=document.getElementById("app");
  root.innerHTML=`<article><section>
  <span>Tur<b>${s.turn}/8</b></span><span>Erzak<b>${s.food}</b></span>
  <span>Altın<b>${s.gold}</b></span><span>Set<b>${s.walls}/3</b></span>
  </section></article><p>${s.message}</p>`;
  if(s.end)return;
  const row=document.createElement("section");
  for(const [a,label] of [["farm","Hasat +7 erzak"],["trade","Ticaret +3 altın"],["build","Set kur −3 altın"]]){
    const b=document.createElement("button");
    b.textContent=label;
    b.disabled=a==="build" && (s.gold<3 || s.walls>=3);
    b.onclick=()=>dispatch(a);
    row.append(b);
  }
  root.append(row);
  root.insertAdjacentHTML("beforeend","<p><small>Her tur 3 erzak tüketilir. Erzak sıfırın altına düşerse kaybedersin.</small></p>");
};
