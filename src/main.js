ObjC.import('Cocoa');
ObjC.import('WebKit');

// Øk SHELL_VERSION bare når denne fila (selve vinduet) endres.
// Da må brukerne laste ned ny .dmg; ellers holder det å oppdatere index.html.
var SHELL_VERSION = 1;

var win, web, delegate, bridge;

ObjC.registerSubclass({
  name: 'KlikktestWindowDelegate',
  protocols: ['NSWindowDelegate'],
  methods: {
    'windowWillClose:': {
      types: ['void', ['id']],
      implementation: function (n) {
        $.NSApplication.sharedApplication.terminate(null);
      }
    }
  }
});

ObjC.registerSubclass({
  name: 'KlikktestBridge',
  protocols: ['WKScriptMessageHandler'],
  methods: {
    'userContentController:didReceiveScriptMessage:': {
      types: ['void', ['id', 'id']],
      implementation: function (ucc, msg) {
        try { handleMessage(ObjC.deepUnwrap(msg.body)); } catch (e) {}
      }
    }
  }
});

function info(key) {
  var v = $.NSBundle.mainBundle.objectForInfoDictionaryKey(key);
  return v.isNil() ? '' : ObjC.unwrap(v);
}

function cmpVersion(a, b) {
  var x = String(a).split('.').map(Number), y = String(b).split('.').map(Number);
  for (var i = 0; i < 3; i++) {
    var d = (x[i] || 0) - (y[i] || 0);
    if (d) return d > 0 ? 1 : -1;
  }
  return 0;
}

function supportDir() {
  return ObjC.unwrap($('~/Library/Application Support/Klikktest').stringByExpandingTildeInPath);
}

function readText(path) {
  var s = $.NSString.stringWithContentsOfFileEncodingError(path, $.NSUTF8StringEncoding, null);
  return s.isNil() ? '' : ObjC.unwrap(s).trim();
}

function writeText(path, text) {
  return $(text).writeToFileAtomicallyEncodingError(path, true, $.NSUTF8StringEncoding, null);
}

// Velger nyeste index.html: den som fulgte med appen, eller en nedlastet oppdatering.
function currentPage() {
  var bundled = {
    path: ObjC.unwrap($.NSBundle.mainBundle.pathForResourceOfType('index', 'html')),
    version: info('CFBundleShortVersionString') || '0.0.0'
  };
  var dir = supportDir();
  var v = readText(dir + '/version.txt');
  if (v && cmpVersion(v, bundled.version) > 0 &&
      $.NSFileManager.defaultManager.fileExistsAtPath(dir + '/index.html')) {
    return { path: dir + '/index.html', version: v };
  }
  return bundled;
}

function loadPage(justUpdated) {
  var page = currentPage();
  var data = {
    shellVersion: SHELL_VERSION,
    webVersion: page.version,
    repo: info('KlikktestRepo'),
    justUpdated: !!justUpdated
  };
  var ucc = web.configuration.userContentController;
  ucc.removeAllUserScripts;
  var script = $.WKUserScript.alloc.initWithSourceInjectionTimeForMainFrameOnly(
    'window.KLIKKTEST = ' + JSON.stringify(data) + ';', 0, true);
  ucc.addUserScript(script);
  var url = $.NSURL.fileURLWithPath(page.path);
  web.loadFileURLAllowingReadAccessToURL(url, url.URLByDeletingLastPathComponent);
}

function handleMessage(m) {
  if (!m || !m.type) return;
  if (m.type === 'install' && m.html && m.version) {
    // Godta bare noe som ser ut som en hel Klikktest-side
    if (m.html.indexOf('<title>Klikktest</title>') < 0) return;
    var dir = supportDir();
    $.NSFileManager.defaultManager.createDirectoryAtPathWithIntermediateDirectoriesAttributesError(dir, true, $(), null);
    if (writeText(dir + '/index.html', m.html) && writeText(dir + '/version.txt', m.version)) {
      loadPage(true);
    }
  } else if (m.type === 'open' && /^https:\/\/github\.com\//.test(m.url || '')) {
    $.NSWorkspace.sharedWorkspace.openURL($.NSURL.URLWithString(m.url));
  }
}

function run() {
  var app = $.NSApplication.sharedApplication;
  var frame = $.NSMakeRect(0, 0, 560, 640);
  // titled | closable | miniaturizable | resizable | fullSizeContentView
  var style = 1 | 2 | 4 | 8 | (1 << 15);
  win = $.NSWindow.alloc.initWithContentRectStyleMaskBackingDefer(frame, style, $.NSBackingStoreBuffered, false);
  win.title = 'Klikktest';
  win.titlebarAppearsTransparent = true;
  win.titleVisibility = 1; // skjul tittel-tekst
  win.minSize = $.NSMakeSize(460, 520);
  win.releasedWhenClosed = false;

  var conf = $.WKWebViewConfiguration.alloc.init;
  bridge = $.KlikktestBridge.alloc.init;
  conf.userContentController.addScriptMessageHandlerName(bridge, 'klikktest');
  web = $.WKWebView.alloc.initWithFrameConfiguration(frame, conf);
  web.autoresizingMask = 2 | 16; // width + height

  loadPage(false);

  win.contentView = web;
  delegate = $.KlikktestWindowDelegate.alloc.init;
  win.delegate = delegate;
  win.center;
  win.makeKeyAndOrderFront(null);
  app.activateIgnoringOtherApps(true);
}
