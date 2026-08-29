(()=>{
 const body=document.body,toggle=document.querySelector('[data-nav-toggle]');
 const setOpen=open=>{body.classList.toggle('nav-open',open);toggle?.setAttribute('aria-expanded',String(open));if(open)document.querySelector('.sidebar .nav-link.active')?.scrollIntoView({block:'nearest'});};
 toggle?.addEventListener('click',()=>setOpen(!body.classList.contains('nav-open')));
 document.querySelectorAll('[data-nav-close]').forEach(x=>x.addEventListener('click',()=>setOpen(false)));
 document.querySelectorAll('.sidebar .nav-link').forEach(x=>x.addEventListener('click',()=>{if(matchMedia('(max-width: 900px)').matches)setOpen(false);}));
 document.addEventListener('keydown',e=>{if(e.key==='Escape')setOpen(false)});
 matchMedia('(min-width: 901px)').addEventListener('change',e=>{if(e.matches)setOpen(false)});
})();
