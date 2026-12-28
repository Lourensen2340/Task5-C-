(() => {
    // important: assignment requires getUniqIdValue.
    function getUniqIdValue(prefix) {
        // note: builds a unique DOM identifier.
        const safePrefix = prefix || 'id';
        if (window.crypto && typeof window.crypto.randomUUID === 'function') {
            return `${safePrefix}-${window.crypto.randomUUID()}`;
        }
        return `${safePrefix}-${Date.now()}-${Math.floor(Math.random() * 100000)}`;
    }

    window.getUniqIdValue = getUniqIdValue;

    const form = document.getElementById('bulkActionsForm');
    const selectAll = document.querySelector('#selectAll');
    const rowCheckboxes = Array.from(document.querySelectorAll('.row-checkbox'));
    const actionButtons = Array.from(document.querySelectorAll('.bulk-action-btn'));

    rowCheckboxes.forEach((checkbox) => {
        if (!checkbox.id) {
            checkbox.id = getUniqIdValue('user');
        }
    });

    function syncSelectionState() {
        // nota bene: toolbar stays visible; only enabled/disabled state changes.
        const checkedCount = rowCheckboxes.filter(cb => cb.checked).length;
        actionButtons.forEach(btn => {
            btn.disabled = checkedCount === 0;
        });
        if (selectAll instanceof HTMLInputElement) {
            selectAll.checked = rowCheckboxes.length > 0 && checkedCount === rowCheckboxes.length;
            selectAll.indeterminate = checkedCount > 0 && checkedCount < rowCheckboxes.length;
        }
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

    if (window.bootstrap) {
        document.querySelectorAll('[data-bs-toggle="tooltip"]').forEach((el) => {
            new bootstrap.Tooltip(el);
        });
    }

    syncSelectionState();
})();
