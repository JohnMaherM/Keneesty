(()=>{
 const closeAll=except=>document.querySelectorAll('.smart-control.open').forEach(x=>{if(x!==except)x.classList.remove('open')});
 document.addEventListener('click',e=>{if(!e.target.closest('.smart-control'))closeAll()});
 document.addEventListener('keydown',e=>{if(e.key==='Escape')closeAll()});

 document.querySelectorAll('select:not([data-native])').forEach(select=>{
  if(select.closest('.smart-select'))return;
  const root=document.createElement('div');root.className='smart-control smart-select';
  select.parentNode.insertBefore(root,select);root.append(select);select.classList.add('smart-control-native');
  const trigger=document.createElement('button');trigger.type='button';trigger.className='smart-control-trigger';trigger.setAttribute('aria-haspopup','listbox');
  const panel=document.createElement('div');panel.className='smart-control-panel';
  const options=[...select.options],searchable=options.length>6||select.hasAttribute('data-searchable');
  let search=null;if(searchable){search=document.createElement('input');search.type='search';search.className='smart-control-search';search.placeholder='ابحث...';search.autocomplete='off';panel.append(search)}
  const list=document.createElement('div');list.className='smart-control-options';list.setAttribute('role','listbox');panel.append(list);root.append(trigger,panel);
  const label=()=>select.selectedOptions[0]?.textContent?.trim()||'اختر';
  const render=(term='')=>{list.textContent='';const normalized=term.trim().toLocaleLowerCase('ar');options.forEach((option,index)=>{if(normalized&&!option.textContent.toLocaleLowerCase('ar').includes(normalized))return;const item=document.createElement('button');item.type='button';item.className='smart-control-option'+(option.selected?' selected':'');item.dataset.index=index;item.setAttribute('role','option');item.innerHTML=`<span>${option.textContent}</span>${option.selected?'<i>✓</i>':''}`;item.onclick=()=>{select.selectedIndex=index;select.dispatchEvent(new Event('change',{bubbles:true}));trigger.querySelector('span').textContent=label();root.classList.remove('open');render();};list.append(item)});if(!list.children.length)list.innerHTML='<div class="smart-control-empty">لا توجد نتائج</div>';};
  trigger.innerHTML=`<span>${label()}</span><i>⌄</i>`;render();
  trigger.onclick=e=>{e.stopPropagation();const opening=!root.classList.contains('open');closeAll(root);root.classList.toggle('open',opening);trigger.setAttribute('aria-expanded',String(opening));if(opening){render();setTimeout(()=>search?.focus(),0)}};
  search?.addEventListener('input',()=>render(search.value));
  select.addEventListener('change',()=>{trigger.querySelector('span').textContent=label();render(search?.value)});
 });

 document.querySelectorAll('input[list]').forEach(input=>{
  const data=document.getElementById(input.getAttribute('list'));if(!data)return;const values=[...data.options].map(x=>x.value).filter(Boolean);input.removeAttribute('list');
  const parent=input.parentNode,root=document.createElement('div');root.className='smart-control smart-autocomplete';parent.insertBefore(root,input);root.append(input);
  const panel=document.createElement('div');panel.className='smart-control-panel';const list=document.createElement('div');list.className='smart-control-options';panel.append(list);root.append(panel);
  const render=()=>{const term=input.value.trim().toLocaleLowerCase('ar');list.textContent='';values.filter(x=>!term||x.toLocaleLowerCase('ar').includes(term)).slice(0,12).forEach(value=>{const item=document.createElement('button');item.type='button';item.className='smart-control-option';item.textContent=value;item.onclick=()=>{input.value=value;input.dispatchEvent(new Event('change',{bubbles:true}));root.classList.remove('open')};list.append(item)});root.classList.toggle('open',document.activeElement===input&&list.children.length>0)};
  input.addEventListener('focus',render);input.addEventListener('input',render);input.addEventListener('keydown',e=>{if(e.key==='ArrowDown'){e.preventDefault();list.querySelector('button')?.focus()}});
 });
})();
