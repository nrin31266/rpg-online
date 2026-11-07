# NSO — toàn bộ map trong nguồn local

160 ảnh toàn ma trận (156 có atlas nguồn, 4 khôi phục atlas nhờ ma trận trùng); 17 map giữ dữ liệu nhưng thiếu atlas hợp lệ. Các biến thể cùng kiểu vẫn giữ theo từng ID.

[Mẫu tuyển chọn và cách đọc cảnh](README.md) · [Manifest](manifest.json)

[Tổng quan theo 11 kiểu cảnh và đề xuất cho tám vùng game](overview/README.md)


## Tra từng ID

Ảnh dùng nền phẳng, chưa có nền xa/parallax hoặc nhân vật. Map 26/38 giữ nhánh `uwt` sai tọa độ đáng nghi của client local; đọc ghi chú nguồn trước khi dùng chúng làm mẫu nước.

| ID | Tên NSO | Atlas | Kích thước ô | Nhóm cảnh | Ảnh / trạng thái |
| --- | --- | --- | --- | --- | --- |
| 000 | Nhà thi đấu Haruna | 2 | 50×15 | [Võ đài và khu chờ](overview/groups/11-vo-dai-01.png) | [Xem ảnh](originals/000-nha-thi-dau-haruna.png) |
| 001 | Trường Hirosaki | 1 | 80×20 | [Sơn môn và học viện](overview/groups/01-son-mon-01.png) | [Xem ảnh](originals/001-truong-hirosaki.png) |
| 002 | Khu luyện tập | 1 | 60×14 | [Sơn môn và học viện](overview/groups/01-son-mon-01.png) | [Xem ảnh](originals/002-khu-luyen-tap.png) |
| 003 | Đồng Hachi | 1 | 60×17 | [Rừng, đồng và tán cây](overview/groups/03-rung-01.png) | [Xem ảnh](originals/003-dong-hachi.png) |
| 004 | Rừng đào Sakura | 1 | 120×12 | [Rừng, đồng và tán cây](overview/groups/03-rung-01.png) | [Xem ảnh](originals/004-rung-dao-sakura.png) |
| 005 | Rừng trúc Utra | 1 | 80×16 | [Rừng, đồng và tán cây](overview/groups/03-rung-01.png) | [Xem ảnh](originals/005-rung-truc-utra.png) |
| 006 | Thác Kitajima | 1 | 20×81 | [Sông, biển, thác và cầu](overview/groups/04-song-thac-01.png) | [Xem ảnh](originals/006-thac-kitajima.png) |
| 007 | Rừng Mishima | 1 | 250×14 | [Rừng, đồng và tán cây](overview/groups/03-rung-01.png) | [Xem ảnh](originals/007-rung-mishima.png) |
| 008 | Sông Watamaro | 1 | 80×14 | [Sông, biển, thác và cầu](overview/groups/04-song-thac-01.png) | [Xem ảnh](originals/008-song-watamaro.png) |
| 009 | Nghĩa địa Izuko | 1 | 80×14 | [Rừng, đồng và tán cây](overview/groups/03-rung-01.png) | [Xem ảnh](originals/009-nghia-dia-izuko.png) |
| 010 | Làng Kojin | 1 | 80×14 | [Làng, đền và tháp](overview/groups/02-lang-den-01.png) | [Xem ảnh](originals/010-lang-kojin.png) |
| 011 | Miếu Kamo | 1 | 40×40 | [Làng, đền và tháp](overview/groups/02-lang-den-02.png) | [Xem ảnh](originals/011-mieu-kamo.png) |
| 012 | Miếu Oboko | 1 | 90×14 | [Làng, đền và tháp](overview/groups/02-lang-den-02.png) | [Xem ảnh](originals/012-mieu-oboko.png) |
| 013 | Rừng gỗ Kouji | 1 | 40×25 | [Rừng, đồng và tán cây](overview/groups/03-rung-01.png) | [Xem ảnh](originals/013-rung-go-kouji.png) |
| 014 | Rừng Aokigahara | 1 | 80×14 | [Rừng, đồng và tán cây](overview/groups/03-rung-02.png) | [Xem ảnh](originals/014-rung-aokigahara.png) |
| 015 | Vách núi Ito | 1 | 60×16 | [Vách núi, đồi và vòm đá](overview/groups/05-nui-vom-01.png) | [Xem ảnh](originals/015-vach-nui-ito.png) |
| 016 | Thung lũng Taira | 1 | 40×27 | [Vách núi, đồi và vòm đá](overview/groups/05-nui-vom-01.png) | [Xem ảnh](originals/016-thung-lung-taira.png) |
| 017 | Làng Sanzu | 1 | 70×15 | [Làng, đền và tháp](overview/groups/02-lang-den-01.png) | [Xem ảnh](originals/017-lang-sanzu.png) |
| 018 | Sân đền Orochi | 1 | 75×20 | [Làng, đền và tháp](overview/groups/02-lang-den-02.png) | [Xem ảnh](originals/018-san-den-orochi.png) |
| 019 | Ngôi đền Orochi | 1 | 70×17 | [Làng, đền và tháp](overview/groups/02-lang-den-02.png) | [Xem ảnh](originals/019-ngoi-den-orochi.png) |
| 020 | Chân thác Kitajima | 2 | 40×14 | [Sông, biển, thác và cầu](overview/groups/04-song-thac-01.png) | [Xem ảnh](originals/020-chan-thac-kitajima.png) |
| 021 | Đồi Fumimen | 2 | 70×22 | [Vách núi, đồi và vòm đá](overview/groups/05-nui-vom-01.png) | [Xem ảnh](originals/021-doi-fumimen.png) |
| 022 | Làng Tone | 2 | 120×14 | [Làng, đền và tháp](overview/groups/02-lang-den-01.png) | [Xem ảnh](originals/022-lang-tone.png) |
| 023 | Vách Ichidai | 2 | 30×80 | [Vách núi, đồi và vòm đá](overview/groups/05-nui-vom-01.png) | [Xem ảnh](originals/023-vach-ichidai.png) |
| 024 | Đỉnh Ichidai | 2 | 80×20 | [Vách núi, đồi và vòm đá](overview/groups/05-nui-vom-02.png) | [Xem ảnh](originals/024-dinh-ichidai.png) |
| 025 | Đồi Kokoro | 2 | 100×14 | [Vách núi, đồi và vòm đá](overview/groups/05-nui-vom-02.png) | [Xem ảnh](originals/025-doi-kokoro.png) |
| 026 | Cánh đồng Fuki | 2 | 150×13 | [Vách núi, đồi và vòm đá](overview/groups/05-nui-vom-02.png) | [Xem ảnh](originals/026-canh-dong-fuki.png) · có nghi vấn tọa độ uwt |
| 027 | Trường Haruna | 2 | 120×20 | [Sơn môn và học viện](overview/groups/01-son-mon-01.png) | [Xem ảnh](originals/027-truong-haruna.png) |
| 028 | Ký túc xá Haruna | 2 | 50×14 | [Sơn môn và học viện](overview/groups/01-son-mon-01.png) | [Xem ảnh](originals/028-ky-tuc-xa-haruna.png) |
| 029 | Hang Aka | 2 | 64×40 | [Giàn cột và mê cung](overview/groups/08-gian-me-cung-01.png) | [Xem ảnh](originals/029-hang-aka.png) |
| 030 | Suối Akagi | 2 | 120×15 | [Sông, biển, thác và cầu](overview/groups/04-song-thac-01.png) | [Xem ảnh](originals/030-suoi-akagi.png) |
| 031 | Bờ biển Oura | 2 | 100×13 | [Sông, biển, thác và cầu](overview/groups/04-song-thac-01.png) | [Xem ảnh](originals/031-bo-bien-oura.png) |
| 032 | Làng chài | 2 | 116×21 | [Làng, đền và tháp](overview/groups/02-lang-den-01.png) | [Xem ảnh](originals/032-lang-chai.png) |
| 033 | Rừng Moshio | 2 | 140×12 | [Rừng, đồng và tán cây](overview/groups/03-rung-02.png) | [Xem ảnh](originals/033-rung-moshio.png) |
| 034 | Đảo Hebi | 2 | 100×15 | [Sông, biển, thác và cầu](overview/groups/04-song-thac-02.png) | [Xem ảnh](originals/034-dao-hebi.png) |
| 035 | Hang Meiro | 2 | 80×30 | [Giàn cột và mê cung](overview/groups/08-gian-me-cung-01.png) | [Xem ảnh](originals/035-hang-meiro.png) |
| 036 | Đồng Kisei | 2 | 100×18 | [Vách núi, đồi và vòm đá](overview/groups/05-nui-vom-02.png) | [Xem ảnh](originals/036-dong-kisei.png) |
| 037 | Núi Hashigoto | 2 | 80×30 | [Vách núi, đồi và vòm đá](overview/groups/05-nui-vom-01.png) | [Xem ảnh](originals/037-nui-hashigoto.png) |
| 038 | Làng Chakumi | 2 | 80×16 | [Làng, đền và tháp](overview/groups/02-lang-den-01.png) | [Xem ảnh](originals/038-lang-chakumi.png) · có nghi vấn tọa độ uwt |
| 039 | Sông băng Yamato | 3 | 135×15 | [Băng tuyết và hang lạnh](overview/groups/06-bang-tuyet-01.png) | [Xem ảnh](originals/039-song-bang-yamato.png) |
| 040 | Cánh đồng Hiya | 3 | 128×16 | [Băng tuyết và hang lạnh](overview/groups/06-bang-tuyet-01.png) | [Xem ảnh](originals/040-canh-dong-hiya.png) |
| 041 | Khu đá đỏ Akai | 3 | 85×28 | [Băng tuyết và hang lạnh](overview/groups/06-bang-tuyet-01.png) | [Xem ảnh](originals/041-khu-da-do-akai.png) |
| 042 | Khu đá đỏ Aiko | 3 | 40×40 | [Băng tuyết và hang lạnh](overview/groups/06-bang-tuyet-01.png) | [Xem ảnh](originals/042-khu-da-do-aiko.png) |
| 043 | Làng Echigo | 3 | 111×21 | [Làng, đền và tháp](overview/groups/02-lang-den-01.png) | [Xem ảnh](originals/043-lang-echigo.png) |
| 044 | Đỉnh Okama | 3 | 67×30 | [Băng tuyết và hang lạnh](overview/groups/06-bang-tuyet-01.png) | [Xem ảnh](originals/044-dinh-okama.png) |
| 045 | Hang núi Kurai | 3 | 51×38 | [Hang đá và dung nham](overview/groups/07-hang-dung-nham-01.png) | [Xem ảnh](originals/045-hang-nui-kurai.png) |
| 046 | Hồ Stuki | 3 | 61×30 | [Băng tuyết và hang lạnh](overview/groups/06-bang-tuyet-01.png) | [Xem ảnh](originals/046-ho-stuki.png) |
| 047 | Hẻm núi Takana | 3 | 100×24 | [Băng tuyết và hang lạnh](overview/groups/06-bang-tuyet-01.png) | [Xem ảnh](originals/047-hem-nui-takana.png) |
| 048 | Làng Oshin | 3 | 121×21 | [Làng, đền và tháp](overview/groups/02-lang-den-01.png) | [Xem ảnh](originals/048-lang-oshin.png) |
| 049 | Đền Amaterasu | 3 | 100×24 | [Làng, đền và tháp](overview/groups/02-lang-den-02.png) | [Xem ảnh](originals/049-den-amaterasu.png) |
| 050 | Rừng Kanashii | 3 | 94×26 | [Rừng, đồng và tán cây](overview/groups/03-rung-02.png) | [Xem ảnh](originals/050-rung-kanashii.png) |
| 051 | Rừng Toge | 3 | 70×14 | [Rừng, đồng và tán cây](overview/groups/03-rung-02.png) | [Xem ảnh](originals/051-rung-toge.png) |
| 052 | Rừng Kappa | 3 | 121×20 | [Rừng, đồng và tán cây](overview/groups/03-rung-02.png) | [Xem ảnh](originals/052-rung-kappa.png) |
| 053 | Động Tamatamo | 3 | 50×50 | [Hang đá và dung nham](overview/groups/07-hang-dung-nham-01.png) | [Xem ảnh](originals/053-dong-tamatamo.png) |
| 054 | Đền Harumoto | 3 | 100×13 | [Làng, đền và tháp](overview/groups/02-lang-den-02.png) | [Xem ảnh](originals/054-den-harumoto.png) |
| 055 | Phong ấn Ounio | 3 | 20×60 | [Làng, đền và tháp](overview/groups/02-lang-den-02.png) | [Xem ảnh](originals/055-phong-an-ounio.png) |
| 056 | Nhà thi đấu Ookaza | 3 | 50×15 | [Võ đài và khu chờ](overview/groups/11-vo-dai-01.png) | [Xem ảnh](originals/056-nha-thi-dau-ookaza.png) |
| 057 | Sân sau Miếu Oboko | 1 | 25×14 | [Làng, đền và tháp](overview/groups/02-lang-den-03.png) | [Xem ảnh](originals/057-san-sau-mieu-oboko.png) |
| 058 | Sân sau đền Orochi | 1 | 63×14 | [Làng, đền và tháp](overview/groups/02-lang-den-03.png) | [Xem ảnh](originals/058-san-sau-den-orochi.png) |
| 059 | Mũi Hone | 2 | 60×14 | [Sông, biển, thác và cầu](overview/groups/04-song-thac-02.png) | [Xem ảnh](originals/059-mui-hone.png) |
| 060 | Cửa hang Aka | 2 | 20×15 | [Vách núi, đồi và vòm đá](overview/groups/05-nui-vom-02.png) | [Xem ảnh](originals/060-cua-hang-aka.png) |
| 061 | Cửa biển Kawaguchi | 2 | 50×14 | [Sông, biển, thác và cầu](overview/groups/04-song-thac-02.png) | [Xem ảnh](originals/061-cua-bien-kawaguchi.png) |
| 062 | Hang Chi | 3 | 45×16 | [Băng tuyết và hang lạnh](overview/groups/06-bang-tuyet-02.png) | [Xem ảnh](originals/062-hang-chi.png) |
| 063 | Hang Ha | 3 | 80×15 | [Băng tuyết và hang lạnh](overview/groups/06-bang-tuyet-02.png) | [Xem ảnh](originals/063-hang-ha.png) |
| 064 | Hang Kugyou | 3 | 28×40 | [Băng tuyết và hang lạnh](overview/groups/06-bang-tuyet-02.png) | [Xem ảnh](originals/064-hang-kugyou.png) |
| 065 | Mũi Nuranura | 3 | 23×15 | [Băng tuyết và hang lạnh](overview/groups/06-bang-tuyet-02.png) | [Xem ảnh](originals/065-mui-nuranura.png) |
| 066 | Khe núi Chorochoro | 2 | 65×22 | [Vách núi, đồi và vòm đá](overview/groups/05-nui-vom-01.png) | [Xem ảnh](originals/066-khe-nui-chorochoro.png) |
| 067 | Núi Ontake | 2 | 30×40 | [Sông, biển, thác và cầu](overview/groups/04-song-thac-02.png) | [Xem ảnh](originals/067-nui-ontake.png) |
| 068 | Núi Anzen | 2 | 55×30 | [Sông, biển, thác và cầu](overview/groups/04-song-thac-01.png) | [Xem ảnh](originals/068-nui-anzen.png) |
| 069 | Vách Ainodake | 2 | 60×20 | [Sông, biển, thác và cầu](overview/groups/04-song-thac-01.png) | [Xem ảnh](originals/069-vach-ainodake.png) |
| 070 | Thung lũng chết | 2 | 70×25 | [Vách núi, đồi và vòm đá](overview/groups/05-nui-vom-02.png) | [Xem ảnh](originals/070-thung-lung-chet.png) |
| 071 | Rừng già | 2 | 70×20 | [Rừng, đồng và tán cây](overview/groups/03-rung-01.png) | [Xem ảnh](originals/071-rung-gia.png) |
| 072 | Trường Ookaza | 2 | 80×30 | [Sơn môn và học viện](overview/groups/01-son-mon-01.png) | [Xem ảnh](originals/072-truong-ookaza.png) |
| 073 | Nhà thi đấu Hirosaki | 1 | 50×15 | [Võ đài và khu chờ](overview/groups/11-vo-dai-01.png) | [Xem ảnh](originals/073-nha-thi-dau-hirosaki.png) |
| 074 | Hang Inoshishi | 2 | 20×15 | [Vách núi, đồi và vòm đá](overview/groups/05-nui-vom-03.png) | [Xem ảnh](originals/074-hang-inoshishi.png) |
| 075 | Đấu trường cấp 10 | 0 | 35×10 | — | [Ma trận](layouts/075.bin) — thiếu atlas; server không khởi tạo khu |
| 076 | Đấu trường cấp 20 | 0 | 35×10 | — | [Ma trận](layouts/076.bin) — thiếu atlas; server không khởi tạo khu |
| 077 | Đấu trường cấp 30 | 0 | 52×10 | — | [Ma trận](layouts/077.bin) — thiếu atlas; server không khởi tạo khu |
| 078 | Địa đạo Chikatoya | 3 | 25×34 | [Hang đá và dung nham](overview/groups/07-hang-dung-nham-01.png) | [Xem ảnh](originals/078-dia-dao-chikatoya.png) |
| 079 | Đấu trường cấp 40 | 0 | 52×10 | — | [Ma trận](layouts/079.bin) — thiếu atlas; server không khởi tạo khu |
| 080 | Cửa Chờ | 2 | 25×15 | [Đảo nổi và bệ tiên cảnh](overview/groups/09-dao-noi-01.png) | [Xem ảnh](originals/080-cua-cho.png) |
| 081 | Cửa Siêu Tốc | 1 | 40×15 | [Rừng, đồng và tán cây](overview/groups/03-rung-02.png) | [Xem ảnh](originals/081-cua-sieu-toc.png) |
| 082 | Cửa Né Tránh | 2 | 30×15 | [Đảo nổi và bệ tiên cảnh](overview/groups/09-dao-noi-01.png) | [Xem ảnh](originals/082-cua-ne-tranh.png) |
| 083 | Cửa Phản Đòn | 1 | 35×15 | [Vách núi, đồi và vòm đá](overview/groups/05-nui-vom-03.png) | [Xem ảnh](originals/083-cua-phan-don.png) |
| 084 | Cửa Hỏa | 3 | 25×20 | [Hang đá và dung nham](overview/groups/07-hang-dung-nham-01.png) | [Xem ảnh](originals/084-cua-hoa.png) |
| 085 | Cửa Phong | 2 | 25×25 | [Vách núi, đồi và vòm đá](overview/groups/05-nui-vom-03.png) | [Xem ảnh](originals/085-cua-phong.png) |
| 086 | Cửa Băng | 3 | 31×21 | [Băng tuyết và hang lạnh](overview/groups/06-bang-tuyet-02.png) | [Xem ảnh](originals/086-cua-bang.png) |
| 087 | Cửa Sa Mạc | 3 | 35×12 | [Băng tuyết và hang lạnh](overview/groups/06-bang-tuyet-02.png) | [Xem ảnh](originals/087-cua-sa-mac.png) |
| 088 | Cửa Đồi Núi | 2 | 25×30 | [Vách núi, đồi và vòm đá](overview/groups/05-nui-vom-03.png) | [Xem ảnh](originals/088-cua-doi-nui.png) |
| 089 | Cửa Đầm Lầy | 3 | 40×15 | [Rừng, đồng và tán cây](overview/groups/03-rung-02.png) | [Xem ảnh](originals/089-cua-dam-lay.png) |
| 090 | Cửa Bùa Chú | 1 | 45×15 | [Làng, đền và tháp](overview/groups/02-lang-den-03.png) | [Xem ảnh](originals/090-cua-bua-chu.png) |
| 091 | Động bàn tơ | 3 | 43×13 | [Hang đá và dung nham](overview/groups/07-hang-dung-nham-01.png) | [Xem ảnh](originals/091-dong-ban-to.png) |
| 092 | Hang dơi | 3 | 50×16 | [Hang đá và dung nham](overview/groups/07-hang-dung-nham-01.png) | [Xem ảnh](originals/092-hang-doi.png) |
| 093 | Hang thủ lĩnh | 3 | 35×15 | [Rừng, đồng và tán cây](overview/groups/03-rung-02.png) | [Xem ảnh](originals/093-hang-thu-linh.png) |
| 094 | Hang tổ ong | 3 | 50×20 | [Băng tuyết và hang lạnh](overview/groups/06-bang-tuyet-02.png) | [Xem ảnh](originals/094-hang-to-ong.png) |
| 095 | Động bọ ngựa | 3 | 35×26 | [Hang đá và dung nham](overview/groups/07-hang-dung-nham-02.png) | [Xem ảnh](originals/095-dong-bo-ngua.png) |
| 096 | Hang kỳ đà | 3 | 51×15 | [Hang đá và dung nham](overview/groups/07-hang-dung-nham-02.png) | [Xem ảnh](originals/096-hang-ky-da.png) |
| 097 | Thiên Vương Động | 3 | 30×30 | [Hang đá và dung nham](overview/groups/07-hang-dung-nham-02.png) | [Xem ảnh](originals/097-thien-vuong-dong.png) |
| 098 | Căn cứ địa | 2 | 20×18 | [Võ đài và khu chờ](overview/groups/11-vo-dai-01.png) | [Xem ảnh](originals/098-can-cu-dia.png) |
| 099 | Bạch đài | 2 | 44×20 | [Võ đài và khu chờ](overview/groups/11-vo-dai-02.png) | [Xem ảnh](originals/099-bach-dai.png) |
| 100 | Hành lang giữa | 2 | 52×13 | [Sông, biển, thác và cầu](overview/groups/04-song-thac-02.png) | [Xem ảnh](originals/100-hanh-lang-giua.png) |
| 101 | Hành lang trên | 1 | 56×14 | [Rừng, đồng và tán cây](overview/groups/03-rung-03.png) | [Xem ảnh](originals/101-hanh-lang-tren.png) |
| 102 | Hành lang dưới | 3 | 48×15 | [Băng tuyết và hang lạnh](overview/groups/06-bang-tuyet-03.png) | [Xem ảnh](originals/102-hanh-lang-duoi.png) |
| 103 | Hắc đài | 3 | 44×20 | [Rừng, đồng và tán cây](overview/groups/03-rung-03.png) | [Xem ảnh](originals/103-hac-dai.png) |
| 104 | Cắn cứ địa | 3 | 20×15 | [Võ đài và khu chờ](overview/groups/11-vo-dai-02.png) | [Xem ảnh](originals/104-can-cu-dia.png) |
| 105 | Tam hợp sơn động | 3 | 28×20 | [Băng tuyết và hang lạnh](overview/groups/06-bang-tuyet-03.png) | [Xem ảnh](originals/105-tam-hop-son-dong.png) |
| 106 | Long xà động | 3 | 42×29 | [Băng tuyết và hang lạnh](overview/groups/06-bang-tuyet-03.png) | [Xem ảnh](originals/106-long-xa-dong.png) |
| 107 | Hoàng xà động | 3 | 60×20 | [Rừng, đồng và tán cây](overview/groups/03-rung-03.png) | [Xem ảnh](originals/107-hoang-xa-dong.png) |
| 108 | Xích trùng động | 3 | 50×30 | [Băng tuyết và hang lạnh](overview/groups/06-bang-tuyet-03.png) | [Xem ảnh](originals/108-xich-trung-dong.png) |
| 109 | Ngân lang động | 3 | 46×22 | [Băng tuyết và hang lạnh](overview/groups/06-bang-tuyet-03.png) | [Xem ảnh](originals/109-ngan-lang-dong.png) |
| 110 | Khu báo danh | 1 | 23×14 | [Võ đài và khu chờ](overview/groups/11-vo-dai-02.png) | [Xem ảnh](originals/110-khu-bao-danh.png) |
| 111 | Lôi đài | 2 | 32×18 | [Võ đài và khu chờ](overview/groups/11-vo-dai-01.png) | [Xem ảnh](originals/111-loi-dai.png) |
| 112 | Thất thú ải | 3 | 50×26 | [Rừng, đồng và tán cây](overview/groups/03-rung-03.png) | [Xem ảnh](originals/112-that-thu-ai.png) |
| 113 | Khu vực chờ | 2 | 20×18 | [Võ đài và khu chờ](overview/groups/11-vo-dai-02.png) | [Xem ảnh](originals/113-khu-vuc-cho.png) |
| 114 | Thạch không vực | 2 | 44×32 | [Đảo nổi và bệ tiên cảnh](overview/groups/09-dao-noi-01.png) | [Xem ảnh](originals/114-thach-khong-vuc.png) |
| 115 | Sinh tử vực | 2 | 106×17 | [Giàn cột và mê cung](overview/groups/08-gian-me-cung-01.png) | [Xem ảnh](originals/115-sinh-tu-vuc.png) |
| 116 | Luân hồi kiếp | 3 | 46×31 | [Giàn cột và mê cung](overview/groups/08-gian-me-cung-01.png) | [Xem ảnh](originals/116-luan-hoi-kiep.png) |
| 117 | Khu báo danh | 0 | 33×22 | — | [Ma trận](layouts/117.bin) — thiếu atlas; server không khởi tạo khu |
| 118 | Báo danh gia tộc | 2 | 20×18 | [Võ đài và khu chờ](overview/groups/11-vo-dai-02.png) | [Xem ảnh](originals/118-bao-danh-gia-toc.png) · atlas khôi phục theo ma trận trùng ID 98/131 |
| 119 | Báo danh gia tộc | 3 | 20×15 | [Võ đài và khu chờ](overview/groups/11-vo-dai-02.png) | [Xem ảnh](originals/119-bao-danh-gia-toc.png) · atlas khôi phục theo ma trận trùng ID 104/132 |
| 120 | Sảnh 1 | 0 | 34×19 | — | [Ma trận](layouts/120.bin) — thiếu atlas; server không khởi tạo khu |
| 121 | Hành lang 1 | 0 | 40×14 | — | [Ma trận](layouts/121.bin) — thiếu atlas; server không khởi tạo khu |
| 122 | Hành lang 2 | 0 | 40×13 | — | [Ma trận](layouts/122.bin) — thiếu atlas; server không khởi tạo khu |
| 123 | Hành lang 3 | 0 | 44×15 | — | [Ma trận](layouts/123.bin) — thiếu atlas; server không khởi tạo khu |
| 124 | Sảnh 2 | 0 | 31×22 | — | [Ma trận](layouts/124.bin) — thiếu atlas; server không khởi tạo khu |
| 125 | Độc phong sơn | 2 | 50×30 | [Vách núi, đồi và vòm đá](overview/groups/05-nui-vom-03.png) | [Xem ảnh](originals/125-doc-phong-son.png) |
| 126 | Địa trùng sơn | 2 | 60×21 | [Sông, biển, thác và cầu](overview/groups/04-song-thac-02.png) | [Xem ảnh](originals/126-dia-trung-son.png) |
| 127 | Mộc hỏa vực | 2 | 50×20 | [Giàn cột và mê cung](overview/groups/08-gian-me-cung-01.png) | [Xem ảnh](originals/127-moc-hoa-vuc.png) |
| 128 | Sơn vương trại | 2 | 60×33 | [Vách núi, đồi và vòm đá](overview/groups/05-nui-vom-03.png) | [Xem ảnh](originals/128-son-vuong-trai.png) |
| 129 | Lôi đài | 1 | 23×14 | [Võ đài và khu chờ](overview/groups/11-vo-dai-02.png) | [Xem ảnh](originals/129-loi-dai.png) · atlas khôi phục theo ma trận trùng ID 110/133 |
| 130 | Kẹo chiến | 1 | 92×12 | [Rừng, đồng và tán cây](overview/groups/03-rung-03.png) | [Xem ảnh](originals/130-keo-chien.png) |
| 131 | Kẹo trắng | 2 | 20×18 | [Võ đài và khu chờ](overview/groups/11-vo-dai-03.png) | [Xem ảnh](originals/131-keo-trang.png) |
| 132 | Kẹo đen | 3 | 20×15 | [Võ đài và khu chờ](overview/groups/11-vo-dai-03.png) | [Xem ảnh](originals/132-keo-den.png) |
| 133 | Phòng chờ | 1 | 23×14 | [Võ đài và khu chờ](overview/groups/11-vo-dai-03.png) | [Xem ảnh](originals/133-phong-cho.png) |
| 134 | Núi Doragon | 1 | 44×32 | [Rừng, đồng và tán cây](overview/groups/03-rung-03.png) | [Xem ảnh](originals/134-nui-doragon.png) |
| 135 | Rừng Majo | 2 | 110×15 | [Rừng, đồng và tán cây](overview/groups/03-rung-03.png) | [Xem ảnh](originals/135-rung-majo.png) |
| 136 | Vực Yunikoon | 2 | 44×51 | [Giàn cột và mê cung](overview/groups/08-gian-me-cung-01.png) | [Xem ảnh](originals/136-vuc-yunikoon.png) |
| 137 | Động Kingu | 3 | 120×20 | [Hang đá và dung nham](overview/groups/07-hang-dung-nham-02.png) | [Xem ảnh](originals/137-dong-kingu.png) |
| 138 | Làng Fearri | 3 | 52×20 | [Làng, đền và tháp](overview/groups/02-lang-den-02.png) | [Xem ảnh](originals/138-lang-fearri.png) |
| 139 | Quỷ Sơn | 4 | 60×42 | [Cổ vực và phế tích](overview/groups/10-co-vuc-01.png) | [Xem ảnh](originals/139-quy-son.png) |
| 140 | Sơn Hải Vực | 4 | 60×45 | [Cổ vực và phế tích](overview/groups/10-co-vuc-01.png) | [Xem ảnh](originals/140-son-hai-vuc.png) |
| 141 | Đoạn Sơn | 4 | 72×42 | [Cổ vực và phế tích](overview/groups/10-co-vuc-02.png) | [Xem ảnh](originals/141-doan-son.png) |
| 142 | Đảo Quỷ | 4 | 90×29 | [Cổ vực và phế tích](overview/groups/10-co-vuc-02.png) | [Xem ảnh](originals/142-dao-quy.png) |
| 143 | Sinh Tử Kiều | 4 | 70×35 | [Cổ vực và phế tích](overview/groups/10-co-vuc-02.png) | [Xem ảnh](originals/143-sinh-tu-kieu.png) |
| 144 | Nhân Duyên Lộ | 4 | 120×24 | [Đảo nổi và bệ tiên cảnh](overview/groups/09-dao-noi-01.png) | [Xem ảnh](originals/144-nhan-duyen-lo.png) |
| 145 | Hoang Trấn | 4 | 80×25 | [Cổ vực và phế tích](overview/groups/10-co-vuc-01.png) | [Xem ảnh](originals/145-hoang-tran.png) |
| 146 | Mài Tâm Lộ | 4 | 90×30 | [Cổ vực và phế tích](overview/groups/10-co-vuc-01.png) | [Xem ảnh](originals/146-mai-tam-lo.png) |
| 147 | Bát Thụ Hoang Lâm | 4 | 70×33 | [Cổ vực và phế tích](overview/groups/10-co-vuc-01.png) | [Xem ảnh](originals/147-bat-thu-hoang-lam.png) |
| 148 | Cửu Mộc Hoàng Kiều | 4 | 80×30 | [Cổ vực và phế tích](overview/groups/10-co-vuc-02.png) | [Xem ảnh](originals/148-cuu-moc-hoang-kieu.png) |
| 149 | Lôi đài | 2 | 32×18 | [Võ đài và khu chờ](overview/groups/11-vo-dai-03.png) | [Xem ảnh](originals/149-loi-dai.png) · atlas khôi phục theo ma trận trùng ID 111 |
| 150 | Chiến trường Hirosaki | 0 | 40×20 | — | [Ma trận](layouts/150.bin) — thiếu atlas; server không khởi tạo khu |
| 151 | Chiến trường Haruna | 0 | 44×22 | — | [Ma trận](layouts/151.bin) — thiếu atlas; server không khởi tạo khu |
| 152 | Chiến trường Ookaza | 0 | 42×20 | — | [Ma trận](layouts/152.bin) — thiếu atlas; server không khởi tạo khu |
| 153 | Khu vực giao lưu | 0 | 45×24 | — | [Ma trận](layouts/153.bin) — thiếu atlas; server không khởi tạo khu |
| 154 | Phòng chờ Hirosaki | 0 | 25×14 | — | [Ma trận](layouts/154.bin) — thiếu atlas; server không khởi tạo khu |
| 155 | Phòng chờ Haruna | 0 | 25×18 | — | [Ma trận](layouts/155.bin) — thiếu atlas; server không khởi tạo khu |
| 156 | Phòng chờ Ookaza | 0 | 25×15 | — | [Ma trận](layouts/156.bin) — thiếu atlas; server không khởi tạo khu |
| 157 | Tam Nhân Quan 1 | 1 | 77×15 | [Võ đài và khu chờ](overview/groups/11-vo-dai-03.png) | [Xem ảnh](originals/157-tam-nhan-quan-1.png) |
| 158 | Tam Nhân Quan 2 | 1 | 75×20 | [Làng, đền và tháp](overview/groups/02-lang-den-03.png) | [Xem ảnh](originals/158-tam-nhan-quan-2.png) |
| 159 | Tam Nhân Quan 3 | 1 | 47×27 | [Rừng, đồng và tán cây](overview/groups/03-rung-03.png) | [Xem ảnh](originals/159-tam-nhan-quan-3.png) |
| 160 | Lôi đài | 2 | 32×18 | [Võ đài và khu chờ](overview/groups/11-vo-dai-01.png) | [Xem ảnh](originals/160-loi-dai.png) |
| 161 | Đấu trường | 3 | 32×18 | [Võ đài và khu chờ](overview/groups/11-vo-dai-01.png) | [Xem ảnh](originals/161-dau-truong.png) |
| 162 | Làng Shiiba | 2 | 50×20 | [Làng, đền và tháp](overview/groups/02-lang-den-01.png) | [Xem ảnh](originals/162-lang-shiiba.png) |
| 163 | Hang Kiso | 2 | 60×28 | [Giàn cột và mê cung](overview/groups/08-gian-me-cung-01.png) | [Xem ảnh](originals/163-hang-kiso.png) |
| 164 | Đảo Bay Nokki | 2 | 50×25 | [Đảo nổi và bệ tiên cảnh](overview/groups/09-dao-noi-01.png) | [Xem ảnh](originals/164-dao-bay-nokki.png) |
| 165 | Đền Hashi | 3 | 70×20 | [Làng, đền và tháp](overview/groups/02-lang-den-03.png) | [Xem ảnh](originals/165-den-hashi.png) |
| 166 | Đền Kaiza | 3 | 90×16 | [Làng, đền và tháp](overview/groups/02-lang-den-03.png) | [Xem ảnh](originals/166-den-kaiza.png) |
| 167 | Nghĩa Địa Quan | 3 | 50×100 | [Giàn cột và mê cung](overview/groups/08-gian-me-cung-01.png) | [Xem ảnh](originals/167-nghia-dia-quan.png) |
| 168 | Thánh Địa Fujuka | 2 | 80×30 | [Rừng, đồng và tán cây](overview/groups/03-rung-01.png) | [Xem ảnh](originals/168-thanh-dia-fujuka.png) |
| 169 | Hang Karasumori 92 | 3 | 50×16 | [Hang đá và dung nham](overview/groups/07-hang-dung-nham-02.png) | [Xem ảnh](originals/169-hang-karasumori-92.png) |
| 170 | Hang Karasumori 93 | 3 | 35×15 | [Hang đá và dung nham](overview/groups/07-hang-dung-nham-02.png) | [Xem ảnh](originals/170-hang-karasumori-93.png) |
| 171 | Hang Karasumori 94 | 3 | 50×20 | [Băng tuyết và hang lạnh](overview/groups/06-bang-tuyet-03.png) | [Xem ảnh](originals/171-hang-karasumori-94.png) |
| 172 | Hang Karasumori 95 | 3 | 35×26 | [Hang đá và dung nham](overview/groups/07-hang-dung-nham-03.png) | [Xem ảnh](originals/172-hang-karasumori-95.png) |
| 173 | Hang Karasumori 96 | 3 | 51×15 | [Hang đá và dung nham](overview/groups/07-hang-dung-nham-03.png) | [Xem ảnh](originals/173-hang-karasumori-96.png) |
| 174 | Hang Karasumori 97 | 3 | 30×30 | [Hang đá và dung nham](overview/groups/07-hang-dung-nham-03.png) | [Xem ảnh](originals/174-hang-karasumori-97.png) |
| 175 | Hang Karasumori 91 | 3 | 43×13 | [Hang đá và dung nham](overview/groups/07-hang-dung-nham-03.png) | [Xem ảnh](originals/175-hang-karasumori-91.png) |
| 176 | Hang Nymoz | 3 | 30×30 | [Hang đá và dung nham](overview/groups/07-hang-dung-nham-03.png) | [Xem ảnh](originals/176-hang-nymoz.png) |
