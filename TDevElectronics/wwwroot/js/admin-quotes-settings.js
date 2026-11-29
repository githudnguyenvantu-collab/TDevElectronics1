/* Admin Quote Requests + Settings (D, giai đoạn 2).
   Giao diện do app.js, hero.js, chatbot.js dựng y như template và vẫn đọc/ghi localStorage. Dữ liệu thật nằm trong CSDL:
   SiteBridge/QuoteBridge nạp CSDL vào localStorage trước khi các script chạy; file này bắt mọi thay đổi và gửi về server.
   Server kiểm tra lại toàn bộ giới hạn (số slide, link, ảnh, số hỏi-đáp...). Báo lỗi thì hiện thông báo rồi tải lại để lấy dữ liệu đúng từ CSDL. */
(function () {
  'use strict';
  var P = 'tdev-';
  var SETTINGS = { cfg: 1, fx: 1, hero: 1, homeprods: 1, chatbot: 1 };   // mục lưu ở Settings
  var QUOTES = { aq: 1, qov: 1, qdel: 1 };                               // mục lưu ở Quote Requests
  var SITE_FIELDS = ['site', 'hero', 'heroSub', 'brand', 'annOn', 'ann', 'mnt'];

  var nativeSet = Storage.prototype.setItem, nativeDel = Storage.prototype.removeItem;
  var csrf = function () { return window.TDEV_CSRF || ''; };
  var toast = function (m) { try { window.TDEV_API && window.TDEV_API.toast && window.TDEV_API.toast(m); } catch (e) { } };
  var read = function (k) { try { return JSON.parse(localStorage.getItem(P + k)); } catch (e) { return null; } };

  function post(url, body) {
    var text = JSON.stringify(body);
    return fetch(url, {
      method: 'POST', credentials: 'same-origin', keepalive: text.length < 60000,
      headers: { 'Content-Type': 'application/json', 'RequestVerificationToken': csrf() },
      body: text
    }).then(function (r) { return r.json(); })
      .catch(function () { return { ok: false, message: 'Could not save. Check your connection and try again.' }; });
  }

  // gửi lần lượt để thứ tự lưu giống thứ tự thao tác
  var chain = Promise.resolve();
  function enqueue(fn) {
    chain = chain.then(fn).then(function (res) {
      if (res && res.ok === false) {
        toast(res.message || 'Could not save.');
        setTimeout(function () { location.reload(); }, 1600);   // lấy lại dữ liệu đúng từ CSDL
      }
    });
  }

  var siteKey = function (c) { c = c || {}; return JSON.stringify(SITE_FIELDS.map(function (f) { return c[f]; })); };
  var lastSite = siteKey(read('cfg'));
  var timers = {};
  function later(group, fn) { clearTimeout(timers[group]); timers[group] = setTimeout(fn, 200); }

  function changed(name, value) {
    if (SETTINGS[name]) {
      later('s:' + name, function () {
        if (name === 'cfg') {                                   // cfg còn chứa tùy chọn riêng của admin: chỉ gửi khi phần của website đổi
          var cur = read('cfg'), k = siteKey(cur);
          if (!cur || k === lastSite) return;
          lastSite = k;
          return enqueue(function () { return post('/Admin/Settings/Sync', { key: 'cfg', value: cur }); });
        }
        var v = value === null ? null : read(name);
        if (name === 'fx' && v === null) return;               // không xóa tỷ giá
        enqueue(function () { return post('/Admin/Settings/Sync', { key: name, value: v }); });
      });
    } else if (QUOTES[name]) {
      later('quotes', function () {
        enqueue(function () {
          return post('/Admin/Quotes/Sync', { aq: read('aq') || [], qov: read('qov') || {}, qdel: read('qdel') || [] });
        });
      });
    }
  }

  Storage.prototype.setItem = function (k, v) {
    nativeSet.call(this, k, v);
    if (this === window.localStorage && typeof k === 'string' && k.indexOf(P) === 0) changed(k.slice(P.length), v);
  };
  Storage.prototype.removeItem = function (k) {
    nativeDel.call(this, k);
    if (this === window.localStorage && typeof k === 'string' && k.indexOf(P) === 0) changed(k.slice(P.length), null);
  };

  // Nút Export của trang Quotes gọi server (Excel/PDF). Chặn app.js xuất CSV cục bộ, giữ nguyên việc tải file; thêm bộ lọc đang chọn.
  document.addEventListener('click', function (e) {
    var a = e.target.closest && e.target.closest('.tl a.bo[href]');
    if (!a) return;
    if (a.hasAttribute('data-qexp')) {
      var ad = a.closest('.ad'), u = new URL(a.getAttribute('href'), location.origin);
      var tab = ad && ad.querySelector('.tabs a.on'), box = ad && ad.querySelector('.tl .sf input');
      var status = (ad && ad.dataset.fst) || (tab && tab.getAttribute('data-s')) || '';
      if (status && status !== 'all') u.searchParams.set('status', status); else u.searchParams.delete('status');
      if (box && box.value.trim()) u.searchParams.set('q', box.value.trim()); else u.searchParams.delete('q');
      a.setAttribute('href', u.pathname + u.search);
    }
    e.stopPropagation();                                         // không để app.js xuất thêm một file CSV
  }, true);
})();
