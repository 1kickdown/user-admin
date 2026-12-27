const selectAll = document.getElementById("select-all");
const checks = [...document.querySelectorAll(".user-check")];

function updateSelectAll() {
    const selected = checks.filter(check => check.checked).length;
    selectAll.checked = selected > 0 && selected === checks.length;
    selectAll.indeterminate = selected > 0 && selected < checks.length;
}

selectAll.addEventListener("change", () => {
    checks.forEach(check => check.checked = selectAll.checked);
});
checks.forEach(check => check.addEventListener("change", updateSelectAll));
updateSelectAll();

document.querySelectorAll('[data-bs-toggle="tooltip"]')
    .forEach(element => new bootstrap.Tooltip(element));