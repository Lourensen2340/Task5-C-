(() => {
    const form = document.getElementById('bulkActionsForm');
    const selectAll = document.querySelector < HTMLInputElement > ('#selectAll');
    const rowCheckboxes = Array.from(
        document.querySelectorAll < HTMLInputElement > ('.row-checkbox')
    );
    const actionButtons = Array.from(
        document.querySelectorAll < HTMLButtonElement > ('.bulk-action-btn')
    );
    const counter = document.querySelector < HTMLElement > ('#selectedCounter');

    function syncSelectionState() {
        const checkedCount = rowCheckboxes.filter(cb => cb.checked).length;

        if (counter) {
            counter.textContent = `Выбрано: ${checkedCount}`;
        }
        actionButtons.forEach(btn => {
            btn.disabled = checkedCount === 0;
        });
    }

    selectAll?.addEventListener('change', () => {
        rowCheckboxes.forEach(cb => {
            cb.checked = selectAll.checked;
        });
        syncSelectionState();
    });

    rowCheckboxes.forEach(cb => {
        cb.addEventListener('change', syncSelectionState);
    });

    actionButtons.forEach(btn => {
        btn.addEventListener('click', () => {
            const actionUrl = btn.getAttribute('data-action');
            if (actionUrl && form) {
                form.setAttribute('action', actionUrl);
            }
        });
    });

    form?.addEventListener('submit', (e) => {
        const submitter = e.submitter;
        const confirmText = submitter?.getAttribute('data-confirm');
        if (confirmText && !window.confirm(confirmText)) {
            e.preventDefault();
        }
    });

    syncSelectionState();
})();