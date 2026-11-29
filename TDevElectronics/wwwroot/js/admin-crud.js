/* Admin: Sản phẩm / Danh mục / Đơn hàng — hộp thoại .mdl giống hệt template (a-prod, a-cat, a-ord).
   Dữ liệu vẫn do server xử lý: form Create/Edit được nạp bằng fetch rồi gửi lại bằng fetch.
   Script này phải nạp TRƯỚC app.js để listener capture chạy trước handler td.act của template. */
(function () {
  'use strict';
  var XHR = { 'X-Requested-With': 'XMLHttpRequest' };
  function $(s, r) { return (r || document).querySelector(s); }
  function $$(s, r) { return [].slice.call((r || document).querySelectorAll(s)); }
  function esc(s) { return String(s == null ? '' : s).replace(/[&<>"']/g, function (c) { return { '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]; }); }
  function vi() { return (document.documentElement.lang || '').toLowerCase().indexOf('vi') === 0; }
  function toast(m) { if (window.TDEV_API && TDEV_API.toast) TDEV_API.toast(m); else alert(m); }
  function section() { return $('.ab[data-crud]'); }
  function kind() { var s = section(); return s ? s.getAttribute('data-crud') : ''; }
  function token() { return window.TDEV_CSRF || ($('input[name=__RequestVerificationToken]') || {}).value || ''; }

  /* ---------- toast sau khi tải lại trang / đổi banner .flash thành toast ---------- */
  document.addEventListener('DOMContentLoaded', function () {
    var m = null;
    try { m = sessionStorage.getItem('tdev-admin-toast'); sessionStorage.removeItem('tdev-admin-toast'); } catch (e) { }
    $$('.flash').forEach(function (f) { m = m || f.textContent.trim(); f.remove(); });
    if (m) setTimeout(function () { toast(m); }, 60);
  });
  function reloadWith(msg) {
    try { if (msg) sessionStorage.setItem('tdev-admin-toast', msg); } catch (e) { }
    location.reload();
  }

  /* ---------- hộp thoại ---------- */
  var reloadOnClose = false;
  function closeModal() { var had = $$('.mdl[data-adm]').length; $$('.mdl[data-adm]').forEach(function (m) { m.remove(); }); if (had && reloadOnClose) { reloadOnClose = false; location.reload(); } }
  function openModal(inner) {
    closeModal();
    var m = document.createElement('div');
    m.className = 'mdl'; m.setAttribute('data-adm', '1');
    m.innerHTML = '<div class="cd" role="dialog" aria-modal="true">' + inner + '</div>';
    document.body.appendChild(m);
    var f = $('input:not([type=hidden]):not([type=file]):not([disabled]),textarea,select', m); if (f) try { f.focus(); } catch (e) { }
    return m;
  }
  function head(t) { return '<div class="hx"><h2>' + t + '</h2><button class="x2" type="button" data-mc aria-label="Close">✕</button></div>'; }
  function showErr(m, msg) { var e = $('.er', m); if (!e) return; if (msg) { e.textContent = msg; e.hidden = false; } else e.hidden = true; }
  document.addEventListener('keydown', function (e) { if (e.key === 'Escape') closeModal(); });
  document.addEventListener('mousedown', function (e) { if (e.target.classList && e.target.classList.contains('mdl') && e.target.hasAttribute('data-adm')) closeModal(); });

  /* ---------- xác nhận (Delete product? / Delete category? / Delete order?) ---------- */
  function confirmBox(title, name, onOk, okLabel) {
    var m = openModal(head(title) + '<p class="m"><b>' + esc(name) + '</b> will be permanently removed. This can’t be undone.</p><p class="er" hidden></p>' +
      '<div class="mf"><button class="bt rd" type="button" data-adm-ok>' + (okLabel || 'Delete') + '</button><button class="bo" type="button" data-mc>Cancel</button></div>');
    $('[data-adm-ok]', m).addEventListener('click', function () { onOk(m); });
  }

  /* ---------- gửi POST (fetch) ---------- */
  function post(url, data) {
    var fd = data instanceof FormData ? data : new FormData();
    if (!(data instanceof FormData)) Object.keys(data || {}).forEach(function (k) { fd.append(k, data[k]); });
    if (!fd.has('__RequestVerificationToken')) fd.append('__RequestVerificationToken', token());
    return fetch(url, { method: 'POST', body: fd, headers: XHR, credentials: 'same-origin' });
  }
  /* sau POST của Products/Categories: server redirect về Index → đọc banner .flash trong HTML trả về */
  function flashOf(html) {
    var d = new DOMParser().parseFromString(html, 'text/html'), f = $('.flash', d);
    return { ok: !!(f && /ok|success/.test(f.className)) || (f && !/err|bad|er\b/.test(f.className)), msg: f ? f.textContent.trim() : '', doc: d, err: !!(f && /err|bad/.test(f.className)) };
  }

  /* ---------- form thêm / sửa sản phẩm, danh mục ---------- */
  function formModal(url, what, isEdit, rowName) {
    fetch(url, { headers: XHR, credentials: 'same-origin' }).then(function (r) { return r.text(); }).then(function (html) {
      var doc = new DOMParser().parseFromString(html, 'text/html'), f = $('form.tpl', doc);
      if (!f) return toast('Could not open the form.');
      buildForm(f, what, isEdit, url);
    }).catch(function () { toast('Could not open the form.'); });
  }
  function buildForm(f, what, isEdit, url) {
    var title = (isEdit ? 'Edit ' : 'Add ') + what;
    var inner = $('.cd', f), form = document.createElement('form');
    form.method = 'post'; form.enctype = 'multipart/form-data'; form.action = f.getAttribute('action') || url; form.noValidate = true;
    $$('input[type=hidden]', f).forEach(function (h) { form.appendChild(h); });
    while (inner.firstChild) form.appendChild(inner.firstChild);
    var errs = $$('.er div', f).map(function (d) { return d.textContent; });
    var isProd = what === 'product';
    var del = isEdit ? '<button class="bo rd" type="button" data-adm-formdel>Delete</button>' : '';
    var m = openModal(head(title));
    var cd = $('.cd', m);
    cd.appendChild(form);
    var er = document.createElement('p'); er.className = 'er'; er.hidden = true; form.appendChild(er);
    var mf = document.createElement('div'); mf.className = 'mf';
    mf.innerHTML = '<button class="bt" type="submit">Save ' + what + '</button><button class="bo" type="button" data-mc>Cancel</button>' + del;
    form.appendChild(mf);
    if (errs.length) showErr(m, errs.join(' '));
    if (isProd) tidyProduct(form, isEdit);
    tidyImages(form);
    var s = document.createElement('script'); s.src = '/js/admin-catalog.js?r=' + Date.now(); document.body.appendChild(s);
    form.addEventListener('submit', function (ev) { ev.preventDefault(); submitForm(m, form, what, isEdit, 0); });
    if (isEdit) $('[data-adm-formdel]', m).addEventListener('click', function () {
      var tr = $('tr[data-id="' + (new URL(form.action, location.href).pathname.split('/').pop()) + '"]');
      askDelete(tr);
    });
  }
  /* ẩn các ô mà template không có (SKU, Type, spec thẻ, Warranty, bảng giá theo số lượng) — dữ liệu vẫn được gửi */
  function tidyProduct(form, isEdit) {
    ['Sku', 'Type', 'Spec', 'Warranty'].forEach(function (n) { var i = $('[name=' + n + ']', form); if (i) { var l = i.closest('label'); (l || i).setAttribute('data-adm-hide', ''); } });
    $$('.m', form).forEach(function (p) { if (/Quantity pricing/.test(p.textContent)) p.setAttribute('data-adm-hide', ''); });
    $$('.g2s', form).forEach(function (g) { if ($('[name^="Tiers["]', g)) g.setAttribute('data-adm-hide', ''); });
    var PH = { Highlights: 'Up to 18 hours of battery life\nSilent, fanless design', Specs: 'Display: 6.1” OLED\nMemory: 8GB', Delivery: 'Free delivery in 2–3 business days\n12-month manufacturer warranty' };
    Object.keys(PH).forEach(function (n) { var t = $('[name=' + n + ']', form); if (t && !t.getAttribute('placeholder')) t.setAttribute('placeholder', PH[n]); });
    /* ghi chú tỷ giá như template */
    var price = $('[name=Price]', form);
    if (price) {
      var fx = 25000; try { var raw = JSON.parse(localStorage.getItem('tdev-fx') || 'null'); if (raw && +raw > 1000) fx = +raw; } catch (e) { }
      var g = price.closest('.g2s'), note = document.createElement('p'); note.className = 'm'; note.id = 'pf-fx';
      note.textContent = 'Rate: 1 USD = ' + fx.toLocaleString('en-US') + ' VND';
      if (g && g.parentNode) g.parentNode.insertBefore(note, g.nextSibling);
    }
  }
  /* ảnh: khung xem trước .pv + nút "Remove image" như template */
  function tidyImages(form) {
    var pimg = $('.pimg', form);
    if (pimg) {
      var card = $('.imgcard', pimg), src = card && $('img', card) ? $('img', card).getAttribute('src') : '';
      var pv = document.createElement('div'); pv.className = 'pv'; pv.setAttribute('role', 'img'); pv.setAttribute('aria-label', 'Product image preview');
      if (src) { pv.style.backgroundImage = "url('" + src + "')"; pv.classList.add('has'); } else pv.textContent = 'Default illustration';
      pimg.insertBefore(pv, pimg.firstChild);
      var rm = $('input[name=RemoveMain]', pimg), file = $('input[type=file]', pimg), btn = null;
      if (card) card.remove();
      if (rm) {
        var cb = document.createElement('input'); cb.type = 'hidden'; cb.name = 'RemoveMain'; cb.value = 'false'; pimg.appendChild(cb);
        btn = document.createElement('button'); btn.type = 'button'; btn.className = 'bo'; btn.textContent = 'Remove image';
        file.parentNode.appendChild(btn);
        btn.addEventListener('click', function () { cb.value = 'true'; pv.style.backgroundImage = ''; pv.classList.remove('has'); pv.textContent = 'Default illustration'; btn.hidden = true; });
      }
      file.addEventListener('change', function () {
        var f = file.files && file.files[0]; if (!f) return;
        pv.textContent = ''; pv.classList.add('has'); pv.style.backgroundImage = "url('" + URL.createObjectURL(f) + "')"; if (btn) btn.hidden = true;
        if (cb) cb.value = 'false';
      });
    }
    /* danh mục: ảnh thẻ + banner */
    $$('.cimga', form).forEach(function (box) {
      var chk = $('input[type=checkbox]', box); if (!chk) return;
      var prev = box.previousElementSibling, hid = document.createElement('input');
      hid.type = 'hidden'; hid.name = chk.name; hid.value = 'false';
      var l = chk.closest('label'); if (l) l.remove();
      box.appendChild(hid);
      var b = document.createElement('button'); b.type = 'button'; b.className = 'bo'; b.textContent = 'Remove image'; box.appendChild(b);
      b.addEventListener('click', function () { hid.value = 'true'; if (prev) { prev.style.backgroundImage = ''; prev.classList.remove('on'); } b.hidden = true; });
      var fi = $('input[type=file]', box);
      fi.addEventListener('change', function () { var f = fi.files && fi.files[0]; if (f && prev) { prev.style.backgroundImage = "url('" + URL.createObjectURL(f) + "')"; prev.classList.add('on'); hid.value = 'false'; } });
    });
  }
  function skuFrom(form) {
    var cat = $('[name=CategoryId]', form), cn = cat && cat.selectedOptions[0] ? cat.selectedOptions[0].textContent : 'GEN';
    var nm = ($('[name=Name]', form).value || '').toUpperCase().replace(/[^A-Z0-9]/g, '');
    return (cn.toUpperCase().replace(/[^A-Z]/g, '').slice(0, 3) || 'GEN') + '-' + (nm.slice(0, 8) || 'ITEM');
  }
  function submitForm(m, form, what, isEdit, attempt) {
    showErr(m, '');
    var sku = $('[name=Sku]', form);
    if (sku && !sku.value.trim()) sku.value = skuFrom(form) + (attempt ? '-' + (attempt + 1) : '');
    var btn = $('button[type=submit]', form); btn.disabled = true;
    post(form.action, new FormData(form)).then(function (r) {
      return r.text().then(function (html) { return { r: r, html: html }; });
    }).then(function (x) {
      btn.disabled = false;
      var path = new URL(x.r.url, location.href).pathname.toLowerCase();
      var back = /\/(create|edit)(\/|$)/.test(path) === false && x.r.redirected;
      if (back) { var fl = flashOf(x.html); return reloadWith(fl.msg || (what === 'product' ? 'Product saved' : 'Category saved')); }
      var d = new DOMParser().parseFromString(x.html, 'text/html');
      var msgs = $$('form.tpl .er div', d).map(function (e) { return e.textContent; });
      /* SKU trùng (khi tự sinh): thử lại với hậu tố */
      if (sku && !isEdit && attempt < 8 && msgs.some(function (t) { return /sku/i.test(t); })) { sku.value = ''; return submitForm(m, form, what, isEdit, attempt + 1); }
      showErr(m, msgs.length ? msgs.join(' ') : 'Could not save. Please check the fields.');
    }).catch(function () { btn.disabled = false; showErr(m, 'Could not save. Please try again.'); });
  }

  /* ---------- xóa ---------- */
  function askDelete(tr) {
    if (!tr) return;
    var k = kind(), name = tr.getAttribute('data-name') || tr.getAttribute('data-id');
    if (k === 'usr') name = tr.getAttribute('data-name') + ' (' + tr.getAttribute('data-email') + ')';
    if (k === 'cat') {
      var n = +tr.getAttribute('data-count') || 0;
      if (n) { closeModal(); return toast('Can’t delete “' + name + '” yet: move its ' + n + ' product' + (n == 1 ? '' : 's') + ' to another category first.'); }
    }
    var title = k === 'prod' ? 'Delete product?' : k === 'cat' ? 'Delete category?' : k === 'usr' ? 'Delete user?' : 'Delete order?';
    confirmBox(title, name, function (m) {
      var btn = $('[data-adm-ok]', m); btn.disabled = true;
      post(tr.getAttribute('data-del'), {}).then(function (r) {
        if (k === 'ord' || k === 'usr') return r.json().then(function (j) { if (j.ok) reloadWith(j.message); else { btn.disabled = false; showErr(m, j.message); } });
        return r.text().then(function (html) { var fl = flashOf(html); if (fl.err) { btn.disabled = false; showErr(m, fl.msg); } else reloadWith(fl.msg || 'Deleted'); });
      }).catch(function () { btn.disabled = false; showErr(m, 'Could not delete. Please try again.'); });
    });
  }

  /* ---------- đơn hàng: xem / hủy / cập nhật trạng thái ---------- */
  var REASONS = ['Out of stock', 'Payment not received', 'Customer asked to cancel', 'Suspected fraud', 'Wrong item or details', 'Other'];
  function cancelBox(code) {
    var m = openModal(head('Cancel order <span data-notr>' + esc(code) + '</span>') +
      '<p class="m">The customer will see this reason on their order.</p>' +
      '<label class="fld"><small>Reason for cancelling *</small><select id="cx-r"><option value="">Select a reason</option>' + REASONS.map(function (r) { return '<option>' + r + '</option>'; }).join('') + '</select></label>' +
      '<label class="fld"><small>Details (required if you choose “Other”)</small><textarea id="cx-n" rows="3" maxlength="300"></textarea></label>' +
      '<p class="er" hidden></p><div class="mf"><button class="bt rd" type="button" data-adm-cxok>Cancel order</button><button class="bo" type="button" data-mc>Keep order</button></div>');
    $('[data-adm-cxok]', m).addEventListener('click', function () {
      var r = $('#cx-r', m).value, n = $('#cx-n', m).value.trim();
      if (!r) return showErr(m, 'Please choose a reason.');
      if (r === 'Other' && n.length < 5) return showErr(m, 'Please add a few words of detail.');
      var reason = r === 'Other' ? n : (n ? r + ' — ' + n : r);
      if (reason.length < 5) reason = reason + '.....'.slice(0, 5 - reason.length);
      var row = $('tr[data-id="' + code + '"]'); orderPost(row ? row.getAttribute('data-cancel') : '/Admin/Orders/Cancel/' + encodeURIComponent(code), { reason: reason }, m);
    });
  }
  function orderPost(url, data, m) {
    post(url, data).then(function (r) { return r.json(); }).then(function (j) { if (j.ok) reloadWith(j.message); else showErr(m, j.message); })
      .catch(function () { showErr(m, 'Could not complete the action. Please try again.'); });
  }
  function viewOrder(tr) {
    fetch(tr.getAttribute('data-view'), { headers: XHR, credentials: 'same-origin' }).then(function (r) { if (!r.ok) throw 0; return r.text(); }).then(function (html) {
      var m = openModal(html);
      $('[data-adm-save]', m).addEventListener('click', function () {
        var s = $('#of-s', m).value, code = tr.getAttribute('data-id');
        if (s === 'Cancelled') return cancelBox(code);
        orderPost(this.getAttribute('data-adm-save'), { status: s }, m);
      });
      var c = $('[data-adm-cx]', m); if (c) c.addEventListener('click', function () { cancelBox(tr.getAttribute('data-id')); });
      $('[data-adm-del]', m).addEventListener('click', function () { askDelete(tr); });
    }).catch(function () { toast('Could not open the order.'); });
  }


  /* ---------- người dùng: Edit user + mã mời (giống template) ---------- */
  var RH = { Customer: 'Customer: shops on the storefront. No access to the Admin console.', Admin: 'Admin: manages the store from the Admin console. Cannot place orders or request quotes.' };
  function FD(id, label, val, type) { return '<label class="fld"><small>' + label + '</small><input id="' + id + '" type="' + (type || 'text') + '" value="' + esc(val) + '"></label>'; }
  function userModal(tr) {
    var role = tr.getAttribute('data-role') === 'Admin' ? 'Admin' : 'Customer', act = tr.getAttribute('data-st') === 'Active';
    var m = openModal(head('Edit user') + FD('uf-n', 'Full name *', tr.getAttribute('data-name')) + FD('uf-c', 'Company', tr.getAttribute('data-company') || '') +
      '<div class="g2s"><label class="fld"><small>Role</small><select id="uf-r"><option' + (role === 'Customer' ? ' selected' : '') + '>Customer</option><option' + (role === 'Admin' ? ' selected' : '') + '>Admin</option></select></label>' +
      '<label class="fld"><small>Status</small><select id="uf-s"><option' + (act ? ' selected' : '') + '>Active</option><option' + (act ? '' : ' selected') + '>Inactive</option></select></label></div>' +
      '<p class="m rh" id="uf-rh"><small>' + RH[role] + '</small></p><p class="m"><small>' + esc(tr.getAttribute('data-email')) + ' · changing role or status signs this person out everywhere.</small></p>' +
      '<p class="er" hidden></p><div class="mf"><button class="bt" type="button" data-adm-usave>Save user</button><button class="bo" type="button" data-mc>Cancel</button><button class="bo rd" type="button" data-adm-udel>Delete</button></div>');
    $('#uf-r', m).addEventListener('change', function () { $('#uf-rh small', m).textContent = RH[this.value]; });
    $('[data-adm-udel]', m).addEventListener('click', function () { askDelete(tr); });
    $('[data-adm-usave]', m).addEventListener('click', function () {
      var n = $('#uf-n', m).value.trim(); if (!n) return showErr(m, 'Please enter a full name.');
      var btn = this; btn.disabled = true;
      post(tr.getAttribute('data-edit'), { FullName: n, Company: $('#uf-c', m).value.trim(), Role: $('#uf-r', m).value, IsActive: $('#uf-s', m).value === 'Active' ? 'true' : 'false' })
        .then(function (r) { return r.json(); }).then(function (j) { if (j.ok) reloadWith(j.message); else { btn.disabled = false; showErr(m, j.message); } })
        .catch(function () { btn.disabled = false; showErr(m, 'Could not save. Please try again.'); });
    });
  }
  function inviteModal(url) {
    var m = openModal(head('Create invite code') + '<p class="m">Give a one-time code to a new admin so they can create their own sign-in account on the Admin sign-up page.</p>' +
      FD('iv-e', 'Work email (optional)', '', 'email') + '<p class="m"><small>Leave it empty and the code works with any email. Fill it in to lock the code to that one email.</small></p>' +
      '<label class="fld"><small>Valid for</small><select id="iv-h"><option value="24">24 hours</option><option value="48" selected>48 hours</option><option value="168">7 days</option><option value="720">30 days</option></select></label>' +
      '<p class="er" hidden></p><div class="mf"><button class="bt" type="button" data-adm-ivok>Create code</button><button class="bo" type="button" data-mc>Cancel</button></div>');
    $('[data-adm-ivok]', m).addEventListener('click', function () {
      var btn = this, em = $('#iv-e', m).value.trim(); btn.disabled = true;
      post(url, { email: em, hours: $('#iv-h', m).value }).then(function (r) { return r.json(); }).then(function (j) {
        if (!j.ok) { btn.disabled = false; return showErr(m, j.message); }
        var m2 = openModal(head('Invite code created') + '<p class="m">' + (j.email ? 'This one-time code only works for this email:' : 'This one-time code works with any email.') + '</p>' + (j.email ? '<p><b data-notr>' + esc(j.email) + '</b></p>' : '') +
          '<div class="invc" data-notr>' + esc(j.code) + '</div><p class="m">Expires: ' + esc(j.expires) + '</p>' +
          '<p class="m"><small>It can’t be shown again, so copy it now. The new admin enters it on the Admin sign-up page with their name, email and a password of 12+ characters.</small></p>' +
          '<p class="gr" id="iv-cp" hidden></p><p class="er" hidden></p><div class="mf"><button class="bt" type="button" data-adm-copy="' + esc(j.code) + '">Copy code</button><button class="bo" type="button" data-adm-copy="' + esc(j.link) + '">Copy sign-up link</button><button class="bo" type="button" data-mc>Done</button></div>');
        reloadOnClose = true;   // đóng hộp thoại mã mới thì tải lại để bảng mã mời có dòng mới
        $$('[data-adm-copy]', m2).forEach(function (b) {
          b.addEventListener('click', function () {
            var v = b.getAttribute('data-adm-copy'), ok = function () { var c = $('#iv-cp', m2); c.textContent = 'Copied'; c.hidden = false; };
            if (navigator.clipboard && navigator.clipboard.writeText) navigator.clipboard.writeText(v).then(ok, function () { showErr(m2, 'Could not copy. Select the code and copy it manually.'); });
            else { var t = document.createElement('textarea'); t.value = v; document.body.appendChild(t); t.select(); try { document.execCommand('copy'); ok(); } catch (e) { showErr(m2, 'Could not copy.'); } t.remove(); }
          });
        });
      }).catch(function () { btn.disabled = false; showErr(m, 'Can’t reach the server. Please try again.'); });
    });
  }
  function inviteAct(x) {
    var a = x.getAttribute('data-inv') || x.getAttribute('data-adm-inv'), url = x.getAttribute('data-url');
    if (a === 'new') return inviteModal(url);
    var run = function (m) {
      post(url, {}).then(function (r) { return r.json(); }).then(function (j) { if (j.ok) reloadWith(j.message); else if (m) showErr(m, j.message); else toast(j.message); })
        .catch(function () { if (m) showErr(m, 'Can’t reach the server. Please try again.'); });
    };
    if (a === 'revoke') {
      var m = openModal(head('Revoke this invite code?') + '<p class="m">The code ending in <b data-notr>' + esc(x.getAttribute('data-hint') || '••••') + '</b> will stop working right away. This can’t be undone.</p><p class="er" hidden></p>' +
        '<div class="mf"><button class="bt rd" type="button" data-adm-ok>Revoke</button><button class="bo" type="button" data-mc>Cancel</button></div>');
      $('[data-adm-ok]', m).addEventListener('click', function () { this.disabled = true; run(m); });
    } else run(null);
  }

  /* ---------- xuất PDF / Excel từ bảng đang hiển thị (TDExport có sẵn trong export.js) ---------- */
  var DEF = {
    prod: { title: ['Products', 'Danh sách sản phẩm'], sheet: ['Products', 'Sản phẩm'], file: 'products', head: [['SKU', 'Product', 'Category', 'Retail price', 'Stock', 'Status'], ['SKU', 'Sản phẩm', 'Danh mục', 'Giá bán lẻ', 'Tồn kho', 'Trạng thái']], cols: [1, 0, 2, 3, 4, 5], types: ['s', 's', 's', 's', 'n', 's'] },
    cat: { title: ['Categories', 'Danh sách danh mục'], sheet: ['Categories', 'Danh mục'], file: 'categories', head: [['Category', 'URL slug', 'Products', 'Display order', 'Status'], ['Danh mục', 'Đường dẫn', 'Số sản phẩm', 'Thứ tự hiển thị', 'Trạng thái']], cols: [0, 1, 2, 3, 4], types: ['s', 's', 'n', 'n', 's'] },
    usr: { title: ['Users', 'Danh sách người dùng'], sheet: ['Users', 'Người dùng'], file: 'users', head: [['Name', 'Email', 'Company', 'Role', 'Status'], ['Họ tên', 'Email', 'Công ty', 'Vai trò', 'Trạng thái']], cols: [0, 1, 2, 3, 4], types: ['s', 's', 's', 's', 's'] },
    ord: { title: ['Orders', 'Danh sách đơn hàng / hóa đơn'], sheet: ['Orders', 'Đơn hàng'], file: 'orders', head: [['Order', 'Customer', 'Date', 'Total', 'Status'], ['Mã đơn', 'Khách hàng', 'Ngày', 'Tổng tiền', 'Trạng thái']], cols: [0, 1, 2, 3, 4], types: ['s', 's', 's', 's', 's'] }
  };
  function p2(n) { return String(n).padStart(2, '0'); }
  function doExport(fmt, btn) {
    var d = DEF[kind()], L = vi() ? 1 : 0; if (!d) return;
    var rows = $$('.tw table tr[data-id]', section()).map(function (tr) {
      var tds = $$('td', tr); return d.cols.map(function (c, i) {
        var t = (tds[c] ? tds[c].textContent : '').replace(/\s+/g, ' ').trim();
        if (kind() === 'prod' && c === 4) t = t.replace(/\D.*$/, '');
        return d.types[i] === 'n' ? (+t || 0) : t;
      });
    });
    if (!rows.length) return toast('There is nothing to export yet.');
    if (!window.TDExport) return toast('Export is not available.');
    var now = new Date(), day = now.getFullYear() + '-' + p2(now.getMonth() + 1) + '-' + p2(now.getDate()),
      stamp = p2(now.getDate()) + '/' + p2(now.getMonth() + 1) + '/' + now.getFullYear() + ' ' + p2(now.getHours()) + ':' + p2(now.getMinutes()),
      who = ($('.atop .ur') ? $('.atop .ur').textContent : '').replace(/Sign out|Đăng xuất|Admin|Quản trị|EN|VI|\//g, '').trim() || 'Admin', title = d.title[L];
    try {
      if (fmt === 'pdf') TDExport.download(TDExport.pdf({ title: title, subtitle: 'TDev · ' + rows.length + ' ' + (L ? 'dòng' : 'records') + ' · ' + stamp + ' · ' + who, footer: 'TDev Electronics · ' + title, pageLabel: L ? 'Trang' : 'Page', head: d.head[L], rows: rows, types: d.types }), 'tdev-' + d.file + '-' + day + '.pdf', 'application/pdf');
      else TDExport.download(TDExport.xlsx({ sheet: d.sheet[L], title: title, author: who, head: d.head[L], rows: rows, types: d.types }), 'tdev-' + d.file + '-' + day + '.xlsx', 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet');
      toast(title + ': ' + (fmt === 'pdf' ? 'PDF' : 'Excel') + ' file ready (' + rows.length + ')');
    } catch (e) { toast('Export failed: ' + (e && e.message || e)); }
  }

  /* ---------- bộ lắng nghe chính (capture, chạy trước app.js) ---------- */
  document.addEventListener('click', function (e) {
    var s = section(); if (!s) return;
    var t = e.target;
    if (t.closest && t.closest('[data-mc]') && $('.mdl[data-adm]')) { closeModal(); e.preventDefault(); e.stopImmediatePropagation(); return; }
    var k = kind();
    var nb = t.closest('[data-adm-new]');
    if (nb) { e.preventDefault(); e.stopImmediatePropagation(); formModal(nb.getAttribute('data-adm-new'), k === 'cat' ? 'category' : 'product', false); return; }
    var nt = t.closest('[data-adm-newtoast]');
    if (nt) { e.preventDefault(); e.stopImmediatePropagation(); toast('Orders are created when customers check out'); return; }
    var ex = t.closest('[data-adm-exp]');
    if (ex) { e.preventDefault(); e.stopImmediatePropagation(); doExport(ex.getAttribute('data-adm-exp'), ex); return; }
    var iv = t.closest('[data-adm-inv]');
    if (iv) { e.preventDefault(); e.stopImmediatePropagation(); return inviteAct(iv); }
    var ia = t.closest('td.ia span[role=button]');
    if (ia) { e.preventDefault(); e.stopImmediatePropagation(); return inviteAct(ia); }
    var td = t.closest('td.act');
    if (td && s.contains(td)) {
      var tr = td.closest('tr'); e.preventDefault(); e.stopImmediatePropagation();
      var rm = t.closest('.rm');
      if (rm) {
        if (rm.hasAttribute('data-adm-cx')) return cancelBox(tr.getAttribute('data-id'));
        return askDelete(tr);
      }
      if (k === 'ord') return viewOrder(tr);
      if (k === 'usr') return userModal(tr);
      return formModal(tr.getAttribute('data-edit'), k === 'cat' ? 'category' : 'product', true);
    }
  }, true);
})();
