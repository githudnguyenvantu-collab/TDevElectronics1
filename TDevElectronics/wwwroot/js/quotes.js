/* Form RFQ của khách (D, giai đoạn 2): app.js dựng và kiểm tra form như template; file này gửi yêu cầu vừa tạo về server để lưu CSDL.
   Server tính lại giá theo bảng giá thật (không tin giá từ trình duyệt) và cấp mã Q-xxxx. */
(function () {
  'use strict';
  var P = 'tdev-';
  var nativeSet = Storage.prototype.setItem, nativeDel = Storage.prototype.removeItem;
  var read = function (k) { try { return JSON.parse(localStorage.getItem(P + k)); } catch (e) { return null; } };
  var toast = function (m) { try { window.TDEV_API && window.TDEV_API.toast && window.TDEV_API.toast(m); } catch (e) { } };
  var known = {};
  var snap = read('qdet') || {};
  for (var k in snap) known[k] = 1;

  function text(html) { return new DOMParser().parseFromString(String(html || ''), 'text/html').body.textContent.trim(); }

  function rowOf(code) {
    var rows = read('qrows') || [];
    for (var i = 0; i < rows.length; i++) if (text(rows[i][0]) === code) return rows[i];
    return null;
  }

  function send(code, d) {
    var row = rowOf(code) || [];
    var body = {
      code: code, company: text(row[1]), project: text(row[2]),
      contact: d.contact || '', email: d.email || '', phone: d.phone || '', tax: d.tax || '', date: d.date || '',
      budget: d.budget || '', addr: d.addr || '', notes: d.notes || '',
      lines: (d.lines || []).map(function (l) { return { name: l[0], sku: l[1], qty: l[2] }; })
    };
    fetch('/Quotes/Submit', {
      method: 'POST', credentials: 'same-origin', keepalive: true,
      headers: { 'Content-Type': 'application/json', 'RequestVerificationToken': window.TDEV_CSRF || '' },
      body: JSON.stringify(body)
    }).then(function (r) { return r.json(); }).then(function (res) {
      if (!res.ok) { toast(res.message || 'Could not send the request.'); return; }
      if (res.code && res.code !== code) toast('Quote request ' + res.code + ' sent');
      nativeDel.call(localStorage, P + 'qrows');                // CSDL là nguồn đúng: trang My Quotes đọc từ server
      nativeDel.call(localStorage, P + 'qdet');
    }).catch(function () { toast('Could not send the request. Check your connection.'); });
  }

  Storage.prototype.setItem = function (key, val) {
    nativeSet.call(this, key, val);
    if (this !== window.localStorage || key !== P + 'qdet') return;
    var now = read('qdet') || {};
    for (var code in now) if (!known[code]) { known[code] = 1; send(code, now[code]); }
  };
})();
