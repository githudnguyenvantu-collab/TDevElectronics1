/* Admin (A): chuông thông báo, xác nhận xóa, sao chép, tự gửi form lọc. Không phụ thuộc app.js. */
(function () {
  'use strict';
  var $ = function (s, r) { return (r || document).querySelector(s); };
  var $$ = function (s, r) { return [].slice.call((r || document).querySelectorAll(s)); };

  /* chuông thông báo */
  var bell = $('[data-adm-bell]'), menu = $('[data-adm-bellmenu]');
  if (bell && menu) {
    bell.addEventListener('click', function (e) {
      e.stopPropagation();
      var open = menu.hidden;
      menu.hidden = !open;
      bell.setAttribute('aria-expanded', String(open));
    });
    document.addEventListener('click', function (e) { if (!menu.contains(e.target)) { menu.hidden = true; bell.setAttribute('aria-expanded', 'false'); } });
    document.addEventListener('keydown', function (e) { if (e.key === 'Escape') menu.hidden = true; });
  }

  /* ô tìm kiếm lọc nhanh các dòng của bảng ngay trong trang: <input data-filter-rows> */
  $$('[data-filter-rows]').forEach(function (inp) {
    inp.addEventListener('input', function () {
      var q = inp.value.trim().toLowerCase();
      $$('.tw table tr').forEach(function (tr, i) { if (i === 0 || tr.querySelector('th')) return; tr.hidden = q !== '' && tr.textContent.toLowerCase().indexOf(q) < 0; });
    });
  });

  /* hộp thoại xác nhận cho nút xóa / thu hồi: <button data-confirm="Nội dung"> */
  document.addEventListener('click', function (e) {
    var b = e.target.closest('[data-confirm]');
    if (b && !window.confirm(b.getAttribute('data-confirm'))) { e.preventDefault(); e.stopPropagation(); }
  }, true);

  /* sao chép: <button data-copy="#id"> hoặc data-copy-text="..." */
  document.addEventListener('click', function (e) {
    var b = e.target.closest('[data-copy],[data-copy-text]');
    if (!b) return;
    var text = b.getAttribute('data-copy-text') || ($(b.getAttribute('data-copy')) || {}).textContent || '';
    var done = function () { var t = b.textContent; b.textContent = 'Đã sao chép'; setTimeout(function () { b.textContent = t; }, 1500); };
    if (navigator.clipboard) navigator.clipboard.writeText(text.trim()).then(done);
    else { var ta = document.createElement('textarea'); ta.value = text.trim(); document.body.appendChild(ta); ta.select(); document.execCommand('copy'); ta.remove(); done(); }
  });

  /* select/checkbox có data-autosubmit tự gửi form chứa nó */
  $$('[data-autosubmit]').forEach(function (el) { el.addEventListener('change', function () { el.form && el.form.submit(); }); });

  /* hiện/ẩn khung nhập lý do: <button data-toggle="#id"> */
  document.addEventListener('click', function (e) {
    var b = e.target.closest('[data-toggle]');
    if (!b) return;
    var t = $(b.getAttribute('data-toggle'));
    if (t) { t.classList.toggle('on'); var f = $('textarea,input[type=text]', t); if (f && t.classList.contains('on')) f.focus(); }
  });
})();
