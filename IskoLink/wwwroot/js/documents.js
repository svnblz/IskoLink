(() => {
    const modal = document.querySelector('#document-view');
    const viewer = modal.querySelector('iframe');
    const status = modal.querySelector('p');
    let address;
    let request;
    modal.onclose = () => {
        request?.abort();
        viewer.removeAttribute('src');
        if (address) URL.revokeObjectURL(address);
    };
    document.querySelectorAll('[data-preview]').forEach(link => link.onclick = async event => {
        event.preventDefault();
        request = new AbortController();
        const signal = request.signal;
        modal.querySelector('a').href = link.href;
        viewer.hidden = true;
        status.textContent = 'Loading document…';
        modal.showModal();
        try {
            const response = await fetch(link.href, {signal, cache:'no-store'});
            if (!response.ok || response.redirected) throw Error();
            const bytes = new Uint8Array(await response.arrayBuffer());
            if (signal.aborted) return;
            const type = bytes[0] === 255 && bytes[1] === 216 ? 'image/jpeg'
                : bytes[0] === 137 && bytes[1] === 80 ? 'image/png'
                : String.fromCharCode(...bytes.slice(0,5)) === '%PDF-' ? 'application/pdf' : null;
            if (!type) throw Error();
            address = URL.createObjectURL(new Blob([bytes], {type}));
            viewer.src = address;
            viewer.hidden = false;
            status.textContent = '';
        } catch {
            if (!signal.aborted) status.textContent = 'Preview unavailable. Try downloading the document.';
        }
    });
    document.querySelector('#submission-error')?.showModal();
    const form = document.querySelector('#submission');
    if (form) {
        const review = document.querySelector('#review-application');
        form.onsubmit = event => {
            if (event.submitter?.id !== 'confirm-submit') {
                event.preventDefault();
                review.showModal();
            }
        };
    }
})();