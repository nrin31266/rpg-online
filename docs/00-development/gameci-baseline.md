# Đo thời gian build Huyền Lộ trên GitHub

Xem [hướng dẫn chạy và khôi phục](deploy-and-release.md). Chỉ bấm **Run workflow** khi được phép dùng lượt build. Các số bên dưới thuộc quy trình trước tối ưu. Chưa có số đo sau thay đổi. Windows chỉ còn trong dữ liệu lịch sử.

## Mốc trước tối ưu

[Run 50319187962](https://github.com/nrin31266/rpg-online/actions/runs/50319187962) tại `38f4cc07` ngày 18/12/2026 mất **82 phút 52 giây**. Mỗi dòng tính bằng giây, trừ số lượng asset. Dữ liệu lấy từ mốc thời gian job và step, log GameCI, Asset Pipeline và báo cáo PlayerBuildInfo. Các bước con có thể lồng nhau.

| Chỉ số | Server | Linux | Windows | macOS ARM64 |
| --- | ---: | ---: | ---: | ---: |
| Từ tạo đến bắt đầu job, gồm đợi target trước | 9 | 981 | 2610 | 3808 |
| Tổng job | 964 | 1613 | 1195 | 1076 |
| Checkout | 63 | 62 | 63 | 37 |
| Trong đó fetch LFS | 56,76 | 55,93 | 55,13 | 30,55 |
| Dọn đĩa | 107 | 62 | 109 | 109 |
| Unity Builder | 784 | 1478 | 1013 | 924 |
| Pull image | 98,35 | 62,70 | 93,46 | 138,46 |
| Kích hoạt / trả entitlement | 4,54 / 4,28 | 4,03 / 3,94 | 4,09 / 3,73 | 4,11 / 3,61 |
| Resolve package | 56,29 | 42,86 | 33,54 | 30,20 |
| InitialRefreshV2 | 500,57 | 488,37 | 384,95 | 368,23 |
| Số import thực, local hit bằng 0 | 10.898 | 10.853 | 10.853 | 10.853 |
| ImportOutOfDateAssets | 161,36 | 146,33 | 134,93 | 122,71 |
| AssetDatabase script compilation | 165,03 | 177,00 | 118,82 | 121,79 |
| BuildPlayer | 111,98 | 877,03 | 475,76 | 360,95 |
| ProducePlayerScriptAssemblies | 54,72 | 50,30 | 41,82 | 41,19 |
| Building scenes | 18,34 | 10,85 | 10,87 | 11,08 |
| Writing asset files | 0,45 | 758,14 | 367,31 | 263,04 |
| Tổng thời lượng shader pass có log | — | 487,80 | 155,17 | 149,03 |
| Creating compressed player package | — | 7,29 | 8,58 | 6,34 |
| Postprocess built player | 36,11 | 35,83 | 40,99 | 33,39 |
| Upload artifact | 5 | 6 | 6 | 4 |

**Linux** mất hơn Windows 465 giây trong Builder. Chênh lệch ở Writing asset files là 390,83 giây. Linux xử lý cả GLCore (224,90 giây) và Vulkan (262,90 giây), Windows ghi nhận D3D11. Ba shader nặng trên Linux là `Hidden/Sentis/ConvTranspose` (172,22), `Hidden/Universal Render Pipeline/UberPost` (109,13) và `Hidden/Light2D` (102,11). Thời lượng pass nằm trong quá trình build, có thể chồng lấp. Giữ nguyên API đồ họa, shader và chất lượng.

**Giới hạn phép đo** · Không tách được hàng đợi thuần GitHub, thời gian sinh map hay dung lượng trước dọn đĩa. Step tar hiển thị 0 giây ở độ phân giải giây. Job publish mất 58 giây, gồm checkout 6, download 3 và bước chung deploy, đóng gói, phát hành 46. Server cũ dùng Mono dù image có module IL2CPP. Không lấy 111,98 giây làm mốc compile IL2CPP. Cần đo lại Server cold và warm cùng backend.

## Thay đổi cần kiểm chứng

- Git LFS thống kê toàn repo 3.596 file, 796.103.295 byte. Riêng `apps/game-unity/**` là 996 file, 28.998.891 byte. Runner lấy toàn bộ LFS trong project và kiểm tra pointer. Giữ checkout mã nguồn đầy đủ. Không cache đối tượng LFS hoặc image Docker. Đo riêng pull và ghi kích thước image.
- Dọn đĩa cũ mất tổng 387 giây. [Runner](../../tools/ci_runner.sh) chỉ dọn Android và Haskell trên Linux tạm của GitHub khi dưới ngưỡng dự phòng 64 GiB (26 image và giải nén, 16 cache thô, 22 cho build và đóng gói). Kiểm tra lại 22 GiB sau restore. Đây là ngưỡng ban đầu, cần đối chiếu `df -h` từng bước. Không chạy dọn đồng thời với giải nén vì cùng sử dụng đĩa và cần xác nhận đủ dung lượng trước.
- [OnlineBuild](../../apps/game-unity/Assets/Gameplay/Editor/OnlineBuild.cs) tiếp tục xét hash nguồn, tạo và lưu scene khi cần, Refresh và kiểm tra đủ tám vùng. Đo riêng lượt xuất qua `HL_ZONE_EXPORT_MS`. Không đưa scene do Editor sửa vào cache hoặc bỏ bước chuẩn bị artwork, stripping, kiểm tra QA. Server chỉ định IL2CPP trong batch và kiểm tra GameAssembly cùng metadata trước khi upload. Client vẫn dùng Mono.
- [CLI v0.1.83](https://github.com/game-ci/cli/blob/v0.1.83/src/dependencies.ts) lấy HOME, [Docker](https://github.com/game-ci/cli/blob/v0.1.83/src/model/docker.ts) mount vào `/root`. Theo [Unity 6000.5](https://docs.unity.com/en-us/engine/6000.5/manual/building-and-publishing/build-cache-location-reference), Bee dùng cache ngoài project. Kiểm tra quyền ghi của `/root/.cache/unity3d/bee` trong container thử, UID/GID, số file và byte trên host sau build. Chỉ lưu thư mục con này cho Server. Cần log mới để xác nhận GameCI thực sự tạo và dùng lại dữ liệu.
- Tar giữ quyền thực thi. Chỉ dùng artifact cùng run, kiểm tra digest của Actions, SHA-256 của tar, revision, target và layout. Chưa dùng lại binary từ run khác vì chưa chứng minh tương đương toàn bộ nguồn, cấu hình và công cụ.

## Dung lượng và tính hợp lệ

[GitHub](https://docs.github.com/en/actions/reference/workflows-and-actions/dependency-caching) mặc định 10 GB cache mỗi repo, có thể thu hồi cache không dùng sau 7 ngày. API repo lúc kiểm tra trả về một cache CLI **39.216.704 byte**. Endpoint hạn mức tùy chỉnh trả HTTP 402, chưa xác minh được cấu hình riêng. Không nâng hạn mức. [Mã cache](../../tools/ci_unity.py) lấy số lớn hơn giữa usage và tổng danh sách phân trang, giới hạn tổng 9 GB, mỗi target tối đa 2,1 GB tính cả thế hệ trước (ba target đang hoạt động tối đa 6,3 GB), trừ dự phòng 32 MB mỗi lần ghi. Bỏ qua lưu nếu không đọc được ngân sách. Đây là kiểm tra trước khi ghi, số liệu API có thể trễ.

Tham khảo một Library phát triển đã có sẵn, đơn vị MiB. Artifacts 5.453, PackageCache 2.544, Bee 480, BurstCache 300, ShaderCache 125, ArtifactDB 108, PlayerDataCache 82, ScriptAssemblies 58, SourceAssetDB 28 và Bee ngoài 260. Đây không phải dung lượng runner. Chưa đo được byte nén thực tế từng target trên GitHub.

1. Key tách schema, `HL_CACHE_VERSION`, OS/arch, Editor, target, Server/Player, backend, image ID, Packages, ProjectSettings và cấu hình build. Hash cây Assets gồm script, meta và pointer LFS tạo key mới khi sửa. Prefix chỉ cho fallback trong cùng cấu hình. Unity vẫn kiểm tra nguồn.
2. Ưu tiên Bee ngoài cho Server, sau đó nhóm Library gồm ShaderCache, Bee, BurstCache và PlayerDataCache. Chỉ nhận nhóm import với Artifacts và cả hai DB cùng nhau nếu còn đủ chỗ. Vì vậy lượt trúng cache có thể vẫn import nhiều. Không thu thập HOME, license, PackageCache hoặc log.
3. Đo từng nhóm bằng zstd mức 1, hai luồng. Bỏ nhóm vượt hạn mức. Actions bọc gói một lần nữa, kiểm tra byte thực trong Actions → Caches. Chỉ đề nghị lưu khi build và validation thành công, miss hoặc fallback. Cache cũ không bị ghi đè. Nếu key mới không đủ chỗ, có thể tiếp tục dùng fallback cũ đến khi hết hạn hoặc dọn đúng key.
4. Kiểm tra checksum và đường dẫn trước khi đưa vào project. Cache hỏng thì build lại từ nguồn và bỏ lưu. Nếu bản hợp lệ về cấu trúc nhưng Unity báo lỗi, dùng clean và đổi thế hệ như [hướng dẫn](deploy-and-release.md). Không tự lặp build lỗi.

## Đo lại khi được phép

Trên main, chọn từng target với **mode benchmark**. Ghi SHA, phiên bản, image, lần chạy, hit, byte Library/Bee, byte nén từng nhóm, thời gian tải và giải nén, build, đóng gói cache và lưu, artifact, đĩa và tổng job trong Summary. [Bộ đọc log](../../tools/ci_report.py) chỉ đưa số liệu tổng hợp lên Summary. Thiếu log hoặc bước không có trong báo cáo thì ghi chưa đo. Không tính thời gian chờ matrix vào từng build.

| Ca | Thao tác và kỳ vọng |
| --- | --- |
| Cold | Thế hệ mới, clean tắt, miss và lưu nếu đủ chỗ |
| Warm | Cùng SHA và cấu hình, kiểm tra exact, so tổng thời gian kể cả cache |
| Sửa C# nhỏ | Commit kế tiếp giữ dependency, key mới có thể fallback |
| Sửa asset hoặc meta | Kiểm tra fallback và Unity import lại nội dung đổi |
| Sửa Packages hoặc ProjectSettings | Đổi prefix, không lấy cache thế hệ cấu hình trước |
| Miss | Target chưa lưu hoặc đổi phiên bản cache, vẫn build được |
| Hỏng | Dùng fixture `python3 -m unittest tools.tests.test_ci_unity` làm sai digest, không phá cache dùng chung |
| Clean | Bật clean, không restore hay save cache Unity |

So sánh cold với warm trên cùng target và backend. Đo tổng job kể cả nén và truyền dữ liệu. Chỉ giữ nhóm có lợi khi phần tiết kiệm vượt chi phí restore và save. Ghi số lần đo và trung vị nếu đủ lượt. Mục tiêu 50% chưa được kiểm chứng. Benchmark không đo phát hành thật. Khi có lượt publish được duyệt, kiểm tra riêng checksum, đăng nhập, map, artwork, collider và kết nối Linux và macOS.

**Rollback** · Nếu cache gây lỗi, chạy clean. Nếu cần quay lại logic build cũ, tạo PR khôi phục phần build, giữ trigger thủ công và điều kiện publish trên main. Không khôi phục trigger push từ workflow cũ. Nếu production đã đổi, làm theo [quy trình backup và rollback VM](deploy-and-release.md), đối chiếu giao thức rồi chọn bản Client tương ứng.
