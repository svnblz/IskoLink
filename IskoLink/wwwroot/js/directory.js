(() => {
    const box = document.querySelector('#directory');
    const query = box.querySelector('[type=search]');
    const only = box.querySelector('[type=checkbox]');
    const key = 'isko:saved:' + box.dataset.owner;
    let saved = new Set();
    try { saved = new Set(JSON.parse(localStorage.getItem(key) || '[]')); } catch {}
    const grid = document.querySelector('.category-grid');
    let active;
    let delay;
    let hoverOpened = false;

    function animatePanel(panel, card, opening) {
        if (!panel.animate || matchMedia('(prefers-reduced-motion: reduce)').matches) return;
        const bounds = grid.getBoundingClientRect();
        const rect = card.getBoundingClientRect();
        const inset = [rect.top - bounds.top, bounds.right - rect.right,
            bounds.bottom - rect.bottom, rect.left - bounds.left].map(v => v + 'px').join(' ');
        return panel.animate([
            {clipPath: 'inset(' + inset + ' round 26px)', opacity: 0},
            {clipPath: 'inset(0 round 26px)', opacity: 1}
        ], {duration: 220, easing: opening ? 'ease-out' : 'ease-in', direction: opening ? 'normal' : 'reverse'});
    }

    function closePanel(restoreFocus = false, immediate = false) {
        clearTimeout(delay);
        if (!active) return;
        const {card, panel} = active;
        active = null;
        card.setAttribute('aria-expanded', 'false');
        grid.classList.remove('expanded');
        grid.querySelectorAll('.category-card').forEach(item => item.inert = false);
        panel.inert = true;
        panel.getAnimations().forEach(animation => animation.cancel());
        const animation = !immediate && animatePanel(panel, card, false);
        if (animation) animation.onfinish = () => {
            if (active?.panel !== panel && !grid.classList.contains('filtered')) panel.hidden = true;
        };
        else panel.hidden = true;
        if (restoreFocus) card.focus();
    }

    function showPanel(card, hover) {
        clearTimeout(delay);
        if (active || grid.classList.contains('filtered')) return;
        const panel = document.getElementById(card.getAttribute('aria-controls'));
        active = {card, panel};
        hoverOpened = hover;
        panel.getAnimations().forEach(animation => animation.cancel());
        panel.hidden = false;
        panel.inert = false;
        panel.querySelector('.program-rows').scrollTop = 0;
        card.setAttribute('aria-expanded', 'true');
        grid.classList.add('expanded');
        grid.querySelectorAll('.category-card').forEach(item => item.inert = true);
        animatePanel(panel, card, true);
        if (!hover || matchMedia('(max-width:760px)').matches) {
            panel.querySelector('.close-category').focus({preventScroll: true});
            if (grid.getBoundingClientRect().top < 0 || panel.getBoundingClientRect().bottom > innerHeight) grid.scrollIntoView({block:'start'});
        }
    }

    if (grid) {
        grid.querySelectorAll('.category-card').forEach(card => {
            card.onpointerenter = event => {
                if (event.pointerType !== 'mouse' || active || card.matches(":focus-visible")) return;
                clearTimeout(delay);
                delay = setTimeout(() => showPanel(card, true), 120);
            };
            card.onpointerleave = () => clearTimeout(delay);
            card.onclick = event => showPanel(card, event.pointerType === 'mouse' && event.detail > 0);
        });
        grid.querySelectorAll('.close-category').forEach(button => button.onclick = () => closePanel(true));
        grid.onpointerleave = event => {
            if (event.pointerType === 'mouse' && hoverOpened) closePanel();
        };
        document.addEventListener('keydown', event => {
            if (event.key === 'Escape' && active) closePanel(true);
        });
        document.addEventListener('focusin', event => {
            if (active && !grid.contains(event.target)) closePanel();
        });
    }

    function refresh(keepPanel = false) {
        const term = query.value.trim().toLowerCase();
        const filtered = Boolean(term || only?.checked);
        if (grid && !keepPanel) {
            closePanel(false, true);
            grid.classList.toggle('filtered', filtered);
            grid.querySelectorAll('.program-panel').forEach(panel => {
                panel.hidden = !filtered;
                panel.inert = false;
            });
        }
        let count = 0;
        for (const group of document.querySelectorAll('.directory')) {
            let matches = 0;
            for (const card of group.querySelectorAll('[data-id]')) {
                const selected = saved.has(card.dataset.id);
                const save = card.querySelector('[data-save]');
                if (save) {
                    save.textContent = selected ? 'Remove from saved' : 'Save scholarship';
                    save.setAttribute('aria-pressed', selected);
                }
                card.hidden = (only?.checked && !selected) || !card.textContent.toLowerCase().includes(term);
                if (!card.hidden) matches++;
            }
            count += matches;
            group.hidden = filtered && !matches;
        }
        box.querySelector('output').textContent = count + ' scholarships found';
    }
    document.querySelectorAll('[data-save]').forEach(button => button.onclick = () => {
        const id = button.closest('article').dataset.id;
        if (!saved.delete(id)) saved.add(id);
        refresh(true);
        try { localStorage.setItem(key, JSON.stringify([...saved])); }
        catch { box.querySelector('output').textContent = 'Changes will last until you leave this page.'; }
    });
    window.addEventListener('pageshow', () => {
        try { saved = new Set(JSON.parse(localStorage.getItem(key) || '[]')); } catch {}
        refresh();
    });
    query.value = new URLSearchParams(location.search).get('q') || '';
    box.oninput = () => refresh();
    refresh();
})();