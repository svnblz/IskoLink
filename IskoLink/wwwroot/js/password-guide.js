(() => {
    const guide = document.getElementById('password-guide');
    const input = guide.closest('form').elements.namedItem('Password');
    const rules = guide.querySelectorAll('[data-rule]');
    const status = guide.querySelector('[role="status"]');
    const bar = guide.querySelector('.pg-track div');
    const tests = {
        length: value => value.length >= 8,
        upper: value => /[A-Z]/.test(value),
        lower: value => /[a-z]/.test(value),
        digit: value => /[0-9]/.test(value),
        symbol: value => /[^A-Za-z0-9]/.test(value)
    };

    function update() {
        const value = input.value;
        let count = 0;
        for (const rule of rules) {
            const met = tests[rule.dataset.rule](value);
            rule.classList.toggle('met', met);
            if (met) count++;
        }
        const complete = count === rules.length;
        const label = !value ? '' : complete ? 'All met' : count <= 2 ? 'Weak' : 'Almost there';
        guide.classList.toggle('started', !!value);
        guide.classList.toggle('weak', label === 'Weak');
        bar.style.width = (100 * count / rules.length) + '%';
        const message = value ? label + ' · ' + count + '/' + rules.length : '';
        if (status.textContent !== message) status.textContent = message;
    }
    input.addEventListener('input', update);
    input.addEventListener('change', update);
    input.form.addEventListener('reset', () => requestAnimationFrame(update));
    window.addEventListener('pageshow', update);
    update();
})();
