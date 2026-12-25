(function () {
  var ENDPOINT = 'https://ansv.net/api/track';
  var qs = new URLSearchParams(window.location.search || '');
  var base = {
    site: 'motiwalls.com',
    path: window.location.pathname || '/',
    referrer: document.referrer || '',
    utm_source: qs.get('utm_source') || '',
    utm_medium: qs.get('utm_medium') || '',
    utm_content: qs.get('utm_content') || ''
  };

  function send(payload) {
    try {
      fetch(ENDPOINT, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(payload),
        keepalive: true,
        mode: 'cors'
      }).catch(function () {});
    } catch (_) {}
  }

  send(Object.assign({ event: 'pageview' }, base));

  document.addEventListener('click', function (e) {
    var a = e.target && e.target.closest ? e.target.closest('a[href]') : null;
    if (!a) return;
    var href = a.getAttribute('href') || '';
    var target = '';
    if (/dl\.motiwalls\.com\/.*\.exe(\?|$)/i.test(href)) {
      target = 'installer_exe';
    } else if (/dl\.motiwalls\.com\/.*\.zip(\?|$)/i.test(href)) {
      target = 'portable_zip';
    } else if (/github\.com\/tonychen5577-tech\/MotiWall\/releases/i.test(href)) {
      target = 'github_release';
    }
    if (target) {
      send(Object.assign({ event: 'download_click', target: target }, base));
    }
  }, true);
})();
