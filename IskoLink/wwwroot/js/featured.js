const tabs = document.querySelectorAll('.tabs button');
const panels = document.querySelectorAll('.cards');
const note = document.querySelector('#note');
const original = note.textContent;
tabs.forEach((button,index) => button.onclick = () => {
    tabs.forEach((tab,i) => {
        tab.setAttribute('aria-pressed', i === index);
        panels[i].hidden = i !== index;
    });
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