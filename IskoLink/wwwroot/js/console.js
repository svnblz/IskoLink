const workspace = document.querySelector('[data-admin]');
if (workspace) {
    const key = 'iskolink.admin.' + workspace.dataset.admin + '.';
    workspace.querySelectorAll('[data-preference]').forEach(input => {
        input.checked = localStorage.getItem(key + input.dataset.preference) !== 'off';
        input.onchange = () => localStorage.setItem(key + input.dataset.preference, input.checked ? 'on' : 'off');
    });
    workspace.querySelectorAll('[data-alert]').forEach(row => {
        row.hidden = localStorage.getItem(key + row.dataset.alert) === 'off';
    });
    const empty = workspace.querySelector('#no-alerts');
    if (empty) empty.hidden = !!workspace.querySelector('[data-alert]:not([hidden])');
}
const confirmDialog = document.querySelector('#admin-confirm');
document.querySelectorAll('form[data-confirm]').forEach(form => {
    form.addEventListener('submit', event => {
        if (event.defaultPrevented || form.dataset.approved) return;
        event.preventDefault();
        confirmDialog.querySelector('h2').textContent = form.dataset.confirm;
        confirmDialog.onclose = () => {
            if (confirmDialog.returnValue !== 'yes') return;
            form.dataset.approved = 'true';
            form.requestSubmit();
            delete form.dataset.approved;
        };
        confirmDialog.returnValue = '';
        confirmDialog.showModal();
    });
});