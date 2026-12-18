(() => {
    const dialog = document.querySelector('#decision-preview');
    const form = document.querySelector('[data-decision]').form;
    const remarks = form.elements.adminRemarks;
    const status = form.elements.status;
    remarks.oninput = status.onchange = () => remarks.setCustomValidity('');
    form.querySelectorAll('[data-decision]').forEach(button => {
        button.onclick = () => {
            status.value = button.dataset.decision;
            remarks.setCustomValidity('');
            if (status.value === 'Pending' && !remarks.value.trim()) {
                remarks.setCustomValidity('Explain what the student should revise.');
                remarks.reportValidity();
                return;
            }
            form.requestSubmit();
        };
    });
    let confirmed = false;
    form.onsubmit = event => {
        if (confirmed) return;
        event.preventDefault();
        dialog.querySelector('h2 span').textContent = status.value === 'Pending' && remarks.value.trim()
            ? 'Request revision' : 'Confirm decision';
        dialog.querySelector('h3 span').textContent = status.value;
        dialog.querySelector('section p').textContent = remarks.value.trim();
        dialog.returnValue = '';
        dialog.showModal();
    };
    dialog.onclose = () => {
        if (dialog.returnValue !== 'confirm') return;
        confirmed = true;
        form.requestSubmit();
        confirmed = false;
    };
})();