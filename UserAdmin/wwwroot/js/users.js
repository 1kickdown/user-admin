const selectAll = document.getElementById("select-all");
const checks = [...document.querySelectorAll(".user-check")];
const actions = [...document.querySelectorAll(".user-action")];

function updateSelection() {
    const selected = checks.filter(check => check.checked).length;
    selectAll.checked = selected > 0 && selected === checks.length;
    selectAll.indeterminate = selected > 0 && selected < checks.length;
    actions.forEach(button => button.disabled = selected === 0);
}

selectAll.addEventListener("change", () => {
    checks.forEach(check => check.checked = selectAll.checked);
    updateSelection();
});
checks.forEach(check => check.addEventListener("change", updateSelection));
updateSelection();

document.querySelectorAll('[data-bs-toggle="tooltip"]').forEach(element => new bootstrap.Tooltip(element));