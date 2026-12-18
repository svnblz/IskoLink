const tabs = document.querySelectorAll('.tabs button');
const panels = document.querySelectorAll('.cards');
const note = document.querySelector('#note');
const original = note.textContent;
const switcher = document.querySelector('#featured .tabs');
function positionPill(active) {
    switcher.style.setProperty('--pill-left', active.offsetLeft + 'px');
    switcher.style.setProperty('--pill-width', active.offsetWidth + 'px');
}
positionPill(tabs[0]);
switcher.dataset.ready = '';
const tabResize = new ResizeObserver(() => positionPill(switcher.querySelector('[aria-pressed="true"]')));
tabs.forEach(tab => tabResize.observe(tab));
tabs.forEach((button,index) => button.onclick = () => {
    tabs.forEach((tab,i) => {
        tab.setAttribute('aria-pressed', i === index);
        panels[i].hidden = i !== index;
    });
    positionPill(button);
    note.textContent = index ? 'Confirm eligibility and deadlines with the scholarship provider.' : original;
});
const details = document.querySelector('dialog');
document.querySelectorAll('.cards button').forEach(button => button.onclick = () => {
    const name = button.querySelector('strong').textContent;
    details.querySelector('h2').textContent = name;
    details.querySelector('p').textContent = button.querySelector('span').textContent;
    details.querySelector('a').search = new URLSearchParams({q:name});
    details.showModal();
});