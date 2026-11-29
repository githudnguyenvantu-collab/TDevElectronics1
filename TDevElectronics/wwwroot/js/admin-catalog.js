/* Admin (B): xem trước ảnh, giới hạn ảnh phụ, tự tạo slug. Server vẫn kiểm tra lại tất cả. */
(function () {
  'use strict';
  var MAX = 5 * 1024 * 1024;
  function ok(f) { return /^image\/(jpeg|png|webp)$/.test(f.type) && f.size <= MAX; }
  function preview(input, files) {
    var box = input.parentNode.querySelector('.adm-prev');
    if (!box) { box = document.createElement('div'); box.className = 'imgrow adm-prev'; input.parentNode.appendChild(box); }
    box.innerHTML = '';
    [].forEach.call(files, function (f) {
      var c = document.createElement('div'); c.className = 'imgcard';
      var im = document.createElement('img'); im.src = URL.createObjectURL(f); im.alt = '';
      var s = document.createElement('span'); s.textContent = f.name; c.appendChild(im); c.appendChild(s); box.appendChild(c);
    });
  }
  document.querySelectorAll('input[type=file]').forEach(function (inp) {
    inp.addEventListener('change', function () {
      var files = [].slice.call(inp.files);
      var bad = files.filter(function (f) { return !ok(f); });
      if (bad.length) { alert('Chỉ nhận ảnh JPG, PNG hoặc WebP, tối đa 5 MB.'); inp.value = ''; return preview(inp, []); }
      if (inp.hasAttribute('data-adm-gallery')) {
        var left = 3 - (parseInt(inp.getAttribute('data-adm-existing'), 10) || 0);
        if (files.length > Math.max(left, 0)) { alert('Tối đa 3 ảnh phụ (còn thêm được ' + Math.max(left, 0) + ').'); inp.value = ''; return preview(inp, []); }
      }
      preview(inp, files);
    });
  });
  /* slug tự sinh từ tên khi ô slug còn trống */
  var name = document.querySelector('[data-adm-slugsrc]'), slug = document.querySelector('[data-adm-slug]');
  if (name && slug) {
    var touched = !!slug.value;
    slug.addEventListener('input', function () { touched = true; });
    name.addEventListener('input', function () {
      if (touched) return;
      slug.value = name.value.toLowerCase().normalize('NFD').replace(/[\u0300-\u036f]/g, '').replace(/đ/g, 'd').replace(/[^a-z0-9]+/g, '-').replace(/^-|-$/g, '');
    });
  }
})();
