var form = document.getElementById('payForm');
var btn = document.getElementById('payBtn');

function showPanel() {
    var m = document.querySelector('input[name=Method]:checked').value;
    ['Card', 'ABA'].forEach(function (k) {
        var panel = document.getElementById('p-' + k.replace(' ', '-'));
        if (panel) panel.classList.toggle('d-none', k !== m);
    });
}
document.querySelectorAll('input[name=Method]').forEach(function (r) { r.addEventListener('change', showPanel); });
showPanel();

var num = document.getElementById('CardNumber');
var exp = document.getElementById('Expiry');
var cvv = document.getElementById('Cvv');
var brand = document.getElementById('brand');

num.addEventListener('input', function () {
    var d = num.value.replace(/\D/g, '').slice(0, 19);
    num.value = d.replace(/(.{4})/g, '$1 ').trim();
    brand.textContent = d.startsWith('4') ? 'VISA' : /^(5[1-5]|2[2-7])/.test(d) ? 'Mastercard' : '\u00a0';
});
exp.addEventListener('input', function () {
    var d = exp.value.replace(/\D/g, '').slice(0, 4);
    exp.value = d.length > 2 ? d.slice(0, 2) + '/' + d.slice(2) : d;
});
cvv.addEventListener('input', function () { cvv.value = cvv.value.replace(/\D/g, '').slice(0, 4); });

form.addEventListener('submit', function (e) {
    if (form.dataset.go) return;
    e.preventDefault();
    form.dataset.go = '1';
    btn.disabled = true;
    btn.innerHTML = '<span class="spinner-border spinner-border-sm me-2"></span>Processing payment…';
    setTimeout(function () { form.submit(); }, 1200);
});