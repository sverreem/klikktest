// Tegner Klikktest-ikonet (1024×1024 PNG).  Bruk: osascript -l JavaScript draw-icon.js <ut.png>
ObjC.import('Cocoa');

function run(argv) {
  var S = 1024;
  var rep = $.NSBitmapImageRep.alloc.initWithBitmapDataPlanesPixelsWidePixelsHighBitsPerSampleSamplesPerPixelHasAlphaIsPlanarColorSpaceNameBytesPerRowBitsPerPixel(
    null, S, S, 8, 4, true, false, 'NSDeviceRGBColorSpace', 0, 0);
  var ctx = $.NSGraphicsContext.graphicsContextWithBitmapImageRep(rep);
  $.NSGraphicsContext.saveGraphicsState;
  $.NSGraphicsContext.setCurrentContext(ctx);

  function rgb(hex, a) {
    var n = parseInt(hex.slice(1), 16);
    return $.NSColor.colorWithSRGBRedGreenBlueAlpha(((n >> 16) & 255) / 255, ((n >> 8) & 255) / 255, (n & 255) / 255, a == null ? 1 : a);
  }
  // Tegner med y nedover, som i en vanlig tegning
  function P(x, y) { return $.NSMakePoint(x, S - y); }

  // Bakgrunn: avrundet firkant med fargeovergang (Apples ikon-rutenett: 824 px, hjørne 185)
  var box = $.NSMakeRect(100, 100, 824, 824);
  var shape = $.NSBezierPath.bezierPathWithRoundedRectXRadiusYRadius(box, 185, 185);

  // Myk skygge under
  $.NSGraphicsContext.saveGraphicsState;
  var sh = $.NSShadow.alloc.init;
  sh.shadowColor = rgb('#000000', 0.28);
  sh.shadowOffset = $.NSMakeSize(0, -14);
  sh.shadowBlurRadius = 28;
  sh.set;
  rgb('#5B5CF0').setFill;
  shape.fill;
  $.NSGraphicsContext.restoreGraphicsState;

  var colors = $.NSMutableArray.array;
  ['#FF8A3D', '#FF3D7F', '#7B5CFF', '#2F8BFF'].forEach(function (h) { colors.addObject(rgb(h)); });
  var grad = $.NSGradient.alloc.initWithColors(colors);
  grad.drawInBezierPathAngle(shape, -50);

  // Lys glans øverst
  var gloss = $.NSGradient.alloc.initWithStartingColorEndingColor(rgb('#FFFFFF', 0.22), rgb('#FFFFFF', 0));
  $.NSGraphicsContext.saveGraphicsState;
  shape.addClip;
  gloss.drawInRectAngle($.NSMakeRect(100, 512, 824, 412), -90);
  $.NSGraphicsContext.restoreGraphicsState;

  // Klikk-ringer rundt pilspissen
  var cx = 452, cy = 392;
  [[250, 0.18, 26], [172, 0.35, 26], [96, 0.75, 28]].forEach(function (r) {
    var ring = $.NSBezierPath.bezierPathWithOvalInRect($.NSMakeRect(cx - r[0], S - cy - r[0], r[0] * 2, r[0] * 2));
    ring.lineWidth = r[2];
    rgb('#FFFFFF', r[1]).setStroke;
    ring.stroke;
  });

  // Musepeker
  var arrow = $.NSBezierPath.bezierPath;
  var pts = [[cx, cy], [cx, cy + 410], [cx + 96, cy + 318], [cx + 160, cy + 458], [cx + 226, cy + 428], [cx + 163, cy + 290], [cx + 292, cy + 282]];
  arrow.moveToPoint(P(pts[0][0], pts[0][1]));
  for (var i = 1; i < pts.length; i++) arrow.lineToPoint(P(pts[i][0], pts[i][1]));
  arrow.closePath;
  arrow.lineJoinStyle = 1; // runde hjørner
  arrow.lineWidth = 34;

  $.NSGraphicsContext.saveGraphicsState;
  var sh2 = $.NSShadow.alloc.init;
  sh2.shadowColor = rgb('#2A0E5C', 0.35);
  sh2.shadowOffset = $.NSMakeSize(0, -10);
  sh2.shadowBlurRadius = 24;
  sh2.set;
  rgb('#FFFFFF').setFill; rgb('#FFFFFF').setStroke;
  arrow.stroke; arrow.fill;
  $.NSGraphicsContext.restoreGraphicsState;

  $.NSGraphicsContext.restoreGraphicsState;
  var png = rep.representationUsingTypeProperties(4, $());
  png.writeToFileAtomically(argv[0], true);
  return 'ok';
}
