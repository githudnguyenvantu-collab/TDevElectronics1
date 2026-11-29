/* Admin Orders (C): bấm dòng để mở chi tiết, hộp lý do hủy/từ chối (đếm ký tự, khóa nút khi < 5 ký tự),
   chống bấm gửi form hai lần. Không đụng localStorage; server vẫn kiểm tra lại tất cả. */
(function () {
  'use strict';
  var MIN = 5;
  var $ = function (s, r) { return (r || document).querySelector(s); };
  var $$ = function (s, r) { return [].slice.call((r || document).querySelectorAll(s)); };

  /* bấm cả dòng của bảng đơn để xem chi tiết (không bắt khi bấm vào link, nút, ô nhập) */
  document.addEventListener('click', function (e) {
    if (e.target.closest('a,button,input,select,textarea,label')) return;
    var tr = e.target.closest('tr[data-href]');
    if (tr) window.location.href = tr.getAttribute('data-href');
  });
  $$('tr[data-href]').forEach(function (tr) {
    tr.setAttribute('tabindex', '0');
    tr.addEventListener('keydown', function (e) {
      if (e.key === 'Enter' && e.target === tr) window.location.href = tr.getAttribute('data-href');
    });
  });

  /* hộp lý do: textarea[name=reason] cần >= 5 ký tự thì nút gửi mới bật */
  $$('form.reasonbox').forEach(function (f) {
    var ta = $('textarea[name=reason]', f), btn = $('button[type=submit]', f);
    if (!ta || !btn) return;
    var cnt = document.createElement('small');
    cnt.className = 'cnt';
    ta.parentNode.appendChild(cnt);
    var max = parseInt(ta.getAttribute('maxlength'), 10) || 500;
    function upd() {
      var n = ta.value.trim().length;
      cnt.textContent = n + ' / ' + max + (n < MIN ? ' · at least ' + MIN + ' characters' : '');
      cnt.classList.toggle('bad', n > 0 && n < MIN);
      btn.disabled = n < MIN;
    }
    ta.addEventListener('input', upd);
    upd();
  });

  /* chống bấm hai lần: khóa nút sau khi form hợp lệ được gửi */
  $$('.ab form[method=post]').forEach(function (f) {
    f.addEventListener('submit', function () {
      setTimeout(function () { $$('button[type=submit]', f).forEach(function (b) { b.disabled = true; }); }, 0);
    });
  });

  /* Export PDF/Excel là link tải từ server: chặn app.js xuất thêm một file CSV cục bộ (giữ nguyên việc tải của link) */
  document.addEventListener('click', function (e) {
    if (e.target.closest && e.target.closest('.tl a.bo[href]')) e.stopPropagation();
  }, true);

  /* nút Create Order: app.js của template đã hiện toast "Orders are created when customers check out" */
})();
