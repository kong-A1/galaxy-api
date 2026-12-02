// ส่วนเสริมของหน้า Swagger (เฉพาะ Development): ต้อง login ก่อน, แนบ token และภาษาให้ทุกคำขอ, ปุ่มออกจากระบบ
(function () {
  var KEY = 'galaxy-auth';
  var LANG = 'swagger-lang';

  function load() {
    try { return JSON.parse(sessionStorage.getItem(KEY)); } catch (e) { return null; }
  }

  function toLogin() {
    sessionStorage.removeItem(KEY);
    location.replace('/login.html');
  }

  // ยังไม่ได้ login: ไปหน้า login
  if (!load()) { toLogin(); return; }

  // access token อายุสั้น: ใกล้หมดอายุให้ขอใหม่ด้วย refresh token (ครั้งเดียวต่อรอบ แม้เรียกพร้อมกัน)
  var refreshing = null;
  function refresh() {
    if (!refreshing) {
      refreshing = fetch('/api/auth/refresh', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ refreshToken: load().refreshToken })
      })
        .then(function (r) { return r.ok ? r.json() : Promise.reject(); })
        .then(function (body) {
          var current = load();
          sessionStorage.setItem(KEY, JSON.stringify({
            accessToken: body.data.accessToken,
            refreshToken: body.data.refreshToken,
            expiresAt: Date.now() + body.data.expiresIn * 1000,
            email: current.email
          }));
        })
        .catch(function () { toLogin(); return new Promise(function () {}); })
        .finally(function () { refreshing = null; });
    }
    return refreshing;
  }

  // Swagger เรียกก่อนส่งทุกคำขอ (ตั้งไว้ใน Program.cs ด้วย UseRequestInterceptor)
  window.galaxySwagger = {
    intercept: function (req) {
      req.headers['Accept-Language'] = localStorage.getItem(LANG) || 'th';

      // /api/auth/* ใช้ลองเรียกได้ตามปกติ ไม่แนบ token
      if (req.url.indexOf('/api/auth/') >= 0) return req;

      var auth = load();
      if (!auth) { toLogin(); return req; }

      var ready = auth.expiresAt - Date.now() < 30000 ? refresh().then(load) : Promise.resolve(auth);
      return ready.then(function (a) {
        req.headers['Authorization'] = 'Bearer ' + a.accessToken;
        return req;
      });
    }
  };

  function logout() {
    var auth = load();
    var done = function () { toLogin(); };
    if (!auth) return done();
    fetch('/api/auth/logout', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ refreshToken: auth.refreshToken })
    }).then(done, done);
  }

  function setup() {
    // เอาปุ่ม Authorize และรูปกุญแจออก เพราะ token มาจากหน้า login แล้ว
    var style = document.createElement('style');
    style.textContent = '.swagger-ui .auth-wrapper, .swagger-ui .authorization__btn { display: none !important; }';
    document.head.appendChild(style);

    var select = document.createElement('select');
    select.title = 'Accept-Language';
    select.style.padding = '4px 8px';
    select.innerHTML = '<option value="th">ภาษา: ไทย (th)</option><option value="en">Language: English (en)</option>';
    select.value = localStorage.getItem(LANG) || 'th';
    select.onchange = function () { localStorage.setItem(LANG, select.value); };

    var who = document.createElement('span');
    who.textContent = load().email || '';
    who.style.cssText = 'font-size:14px;color:#52606d;';

    var button = document.createElement('button');
    button.type = 'button';
    button.textContent = 'ออกจากระบบ (Logout)';
    button.style.cssText = 'padding:4px 12px;cursor:pointer;';
    button.onclick = logout;

    var box = document.createElement('div');
    box.style.cssText = 'display:flex;justify-content:flex-end;align-items:center;gap:12px;margin-top:10px;';
    box.append(who, select, button);

    // Swagger UI วาดหน้าทีหลัง จึงรอจนเจอตำแหน่งเดิมของปุ่ม Authorize และวางใหม่ถ้าถูกวาดทับ
    function place() {
      var anchor = document.querySelector('.auth-wrapper');
      if (anchor && !box.isConnected) anchor.parentNode.insertBefore(box, anchor.nextSibling);
    }
    place();
    new MutationObserver(place).observe(document.body, { childList: true, subtree: true });
  }

  if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', setup);
  else setup();
})();
