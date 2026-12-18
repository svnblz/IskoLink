document.querySelectorAll('.password button').forEach(button => {
    button.onclick = () => {
        const input = button.previousElementSibling;
        input.type = input.type === 'password' ? 'text' : 'password';
        button.setAttribute('aria-label', input.type === 'text' ? 'Hide password' : 'Show password');
    };
});

const settings = document.querySelector('[data-settings]');
const filters = document.querySelectorAll('[data-filter]');
if (filters.length) {
    let selected = 'All';
    function filter() {
        const muted = [...document.querySelectorAll('[data-settings] input:not(:checked)')].map(i => i.value);
        let count = 0;
        filters.forEach(b => b.setAttribute('aria-pressed', b.dataset.filter === selected));
        document.querySelectorAll('[data-tags]').forEach(row => {
            const tags = row.dataset.tags.split('|');
            row.hidden = muted.includes(tags[0]) || (selected !== 'All' && !tags.includes(selected));
            if (!row.hidden) count++;
        });
        document.querySelector('#empty').hidden = count > 0;
    }
    settings?.querySelectorAll('input').forEach(input => {
        const key = 'isko.' + settings.dataset.settings + '.' + input.value;
        input.checked = localStorage.getItem(key) !== 'off';
        input.onchange = () => {
            localStorage.setItem(key, input.checked ? 'on' : 'off');
            filter();
        };
    });
    filters.forEach(b => b.onclick = () => { selected = b.dataset.filter; filter(); });
    filter();
}

const search = document.querySelector('#search');
if (search) {
    const input = search.querySelector('input');
    function find() {
        const words = input.value.trim().toLowerCase().split(/\s+/);
        let matches = 0;
        document.querySelectorAll('[data-topic]').forEach(item => {
            const text = (item.dataset.topic + ' ' + item.textContent).toLowerCase();
            item.hidden = !words.every(w => text.includes(w));
            if (!item.hidden) item.open = matches++ === 0;
        });
        document.querySelector('#empty').hidden = matches > 0;
    }
    search.onsubmit = e => { e.preventDefault(); find(); };
    input.oninput = find;
    document.querySelectorAll('[data-term]').forEach(b => b.onclick = () => {
        input.value = b.dataset.term;
        find();
        document.querySelector('#answers').scrollIntoView({block:'nearest'});
    });
}

const upload = document.querySelector('#upload');
if (upload) {
    document.querySelectorAll('[data-select]').forEach(b => b.onclick = () => {
        upload.elements.requirementId.value = b.dataset.select;
        upload.elements.file.click();
    });
    upload.elements.file.onchange = () => {
        if (upload.elements.file.files.length) upload.requestSubmit();
    };
    upload.onsubmit = async event => {
        event.preventDefault();
        const button = upload.querySelector('button');
        button.disabled = true;
        try {
            const response = await fetch(upload.action, {method:'POST', body:new FormData(upload)});
            const result = await response.json();
            if (!response.ok) throw new Error(result.error || 'Check the file and try again.');
            location.reload();
        } catch (error) {
            upload.querySelector('[role=alert]').textContent = error instanceof SyntaxError ?
                'Refresh the page and sign in again.' : error.message;
            button.disabled = false;
        }
    };
}
