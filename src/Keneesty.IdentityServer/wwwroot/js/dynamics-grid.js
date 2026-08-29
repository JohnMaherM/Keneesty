(()=>{
  document.querySelectorAll('.table-card').forEach(card=>{if(!card.querySelector('table'))return;card.classList.add('grid-viewport');const toolbar=card.querySelector('.table-toolbar');card.style.setProperty('--grid-toolbar-height',`${toolbar?.offsetHeight??0}px`);});
  const closeAll=()=>document.querySelectorAll('.column-menu.open').forEach(x=>{x.classList.remove('open');x.style.removeProperty('top');x.style.removeProperty('left');x.style.removeProperty('right');x.style.removeProperty('bottom');});
  const positionMenu=(trigger,menu)=>{if(matchMedia('(max-width: 620px)').matches)return;const rect=trigger.getBoundingClientRect(),gap=8,edge=12,width=menu.offsetWidth,height=menu.offsetHeight;let left=Math.min(Math.max(rect.right-width,edge),innerWidth-width-edge),top=rect.bottom+gap;if(top+height>innerHeight-edge)top=Math.max(edge,rect.top-height-gap);menu.style.left=`${left}px`;menu.style.top=`${top}px`;menu.style.right='auto';menu.style.bottom='auto';};
  document.addEventListener('click',e=>{if(!e.target.closest('.column-menu')&&!e.target.closest('.column-menu-trigger'))closeAll();});
  document.querySelectorAll('.dynamics-grid').forEach(form=>{
    if(!form.id)form.id=`grid-${crypto.randomUUID()}`;
    const table=form.querySelector('table'), filterRow=table?.querySelector('.column-filters');
    if(!filterRow)return;
    const headers=[...table.querySelectorAll('thead tr:first-child th')],cells=[...filterRow.children];
    filterRow.hidden=true;
    headers.forEach((header,index)=>{
      const source=cells[index];if(!source||!source.querySelector('input,select'))return;
      const controls=[...source.querySelectorAll('input,select')];controls.forEach(control=>control.setAttribute('form',form.id));
      const valueControl=controls.find(x=>!x.name.endsWith('Operator')&&!x.name.startsWith('maximum'));
      const rawField=valueControl?.name||'';const sortField=rawField.startsWith('minimum')?rawField.substring(7):rawField.replace(/^filter/,'');
      const active=controls.some(x=>x.value!==''&&!(x.tagName==='SELECT'&&x.selectedIndex===0));
      const trigger=document.createElement('button');trigger.type='button';trigger.className='column-menu-trigger'+(active?' active':'');trigger.innerHTML=`<span>${header.textContent.trim()}</span><i>${active?'●':'⌄'}</i>`;header.textContent='';header.append(trigger);
      const menu=document.createElement('div');menu.className='column-menu';menu.setAttribute('role','dialog');
      const title=document.createElement('div');title.className='column-menu-title';title.innerHTML=`<span><small>تصفية وترتيب</small><strong>${trigger.querySelector('span').textContent}</strong></span><button type="button" aria-label="إغلاق">×</button>`;menu.append(title);
      const body=document.createElement('div');body.className='column-menu-body'+(controls.every(x=>x.type==='number')?' numeric-range':'');controls.forEach((control,controlIndex)=>{const label=document.createElement('label');if(control.type==='number'){const caption=document.createElement('span');caption.className='control-caption';caption.textContent=controlIndex===0?'الحد الأدنى':'الحد الأقصى';label.append(caption);control.placeholder='0';}label.append(control);body.append(label);});menu.append(body);
      if(sortField){const sort=document.createElement('div');sort.className='column-sort-actions';sort.innerHTML='<button type="button" data-direction="asc"><b>↑</b><span>تصاعدي</span></button><button type="button" data-direction="desc"><b>↓</b><span>تنازلي</span></button>';menu.append(sort);sort.querySelectorAll('button').forEach(button=>button.onclick=()=>{let by=form.querySelector('[name=sortBy]'),direction=form.querySelector('[name=sortDirection]');if(!by){by=document.createElement('input');by.type='hidden';by.name='sortBy';form.append(by)}if(!direction){direction=document.createElement('input');direction.type='hidden';direction.name='sortDirection';form.append(direction)}by.value=sortField[0].toLowerCase()+sortField.slice(1);direction.value=button.dataset.direction;form.requestSubmit();});}
      const actions=document.createElement('div');actions.className='column-menu-actions';actions.innerHTML=`<button type="submit" form="${form.id}" class="primary-action">تطبيق</button><button type="button" class="column-clear">مسح</button>`;menu.append(actions);document.body.append(menu);
      trigger.addEventListener('click',e=>{e.stopPropagation();const open=menu.classList.contains('open');closeAll();if(!open){menu.classList.add('open');positionMenu(trigger,menu);menu.querySelector('input,select')?.focus();}});
      title.querySelector('button').onclick=()=>menu.classList.remove('open');
      actions.querySelector('.column-clear').onclick=()=>{controls.forEach(x=>{x.value='';if(x.tagName==='SELECT')x.selectedIndex=0;});form.requestSubmit();};
    });
  });
  addEventListener('resize',closeAll);addEventListener('scroll',closeAll,true);
})();
