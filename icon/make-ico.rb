# Lager Klikktest.ico (Windows-ikon) av PNG-filer.  Bruk: ruby make-ico.rb ut.ico 16.png 32.png ...
out, *pngs = ARGV
imgs = pngs.map { |f| d = File.binread(f); [d[16,4].unpack1("N"), d] }  # bredde fra PNG-headeren
header = [0, 1, imgs.size].pack("vvv")
offset = 6 + 16 * imgs.size
dir = ""; data = ""
imgs.each do |w, d|
  s = w >= 256 ? 0 : w
  dir << [s, s, 0, 0, 1, 32, d.bytesize, offset + data.bytesize].pack("CCCCvvVV")
  data << d
end
File.binwrite(out, header + dir + data)
puts "#{out}: #{imgs.map(&:first).join(', ')} px"
