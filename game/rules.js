window.start=()=>({turn:1,food:8,gold:4,walls:0,message:"Konsey kararını bekliyor.",end:false});
window.step=(s,a)=>{
  const n={...s};
  if(s.end || !["farm","trade","build"].includes(a) || (a==="build" && (s.gold<3 || s.walls>=3))) return n;
  const harvest=a==="farm"?(s.turn%3===0?4:7):0;
  n.food+=harvest-3;
  if(a==="trade") n.gold+=3;
  if(a==="build"){n.gold-=3;n.walls++}
  n.message="Hasat "+harvest+" · Tüketim 3";
  if(n.food<0 || n.turn===8){
    n.end=true;
    n.message=n.food<0?"Erzak tükendi.":n.walls>=3?"Setler dayandı. Limanı kurtardın!":"Fırtına geldi. Setler yetersiz kaldı.";
  }else n.turn++;
  return n;
};

