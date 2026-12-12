# Nguồn tài nguyên — Ngõ 13

## Map04

- Mesh cây lá rộng, gốc/cành/rễ, ba LOD và wind vertex colors do `Blender/build_map04.py` tạo. Không nhận là mô hình chính xác của cây sấu/xà cừ; chỉ dùng dáng cây lá rộng phù hợp bố cục.
- Atlas lá và texture vỏ cây lấy từ Poly Haven `tree_small_02`, CC0. Chỉ dùng texture để dựng cây nhẹ riêng, không nhập lưới 5 triệu tam giác của nguồn. Tường dùng `painted_plaster_wall` với albedo, normal GL, roughness; Unity đóng gói smoothness = 1 − roughness.
- Ba ghế dùng `plastic_monobloc_chair_01`; hai cây chậu dùng `potted_plant_02`, giảm từ nguồn xuống khoảng 19.544 tam giác cho mỗi cây chậu. Bản thân file nguồn trong `AssetLibrary04/` giữ nguyên.
- Âm thanh: Anya_Media, “Forest, close up of trees rustling in the wind.wav”, https://freesound.org/people/Anya_Media/sounds/523389/, CC0 1.0. Dùng bản HQ MP3 công khai https://cdn.freesound.org/previews/523/523389_2010973-hq.mp3. Chuyển mono, chọn đoạn, crossfade hai giây thành loop 24 giây và chuẩn bị cho Unity; không tải WAV qua tài khoản.
- Mô hình mới của nhà/cửa, cloth, shader gió, logic lá rơi và bộ điều khiển âm thanh do mã dự án tạo. Các phần còn lại kế thừa Map03.
- URL và SHA-256 của tài nguyên tải thêm: `AssetLibrary04/Map04Sources/manifest.json`. Giấy phép Poly Haven: https://polyhaven.com/license. **Powered by Poly Haven**.

## Bộ nguồn mỹ thuật 04 — chưa tích hợp Map03

`AssetLibrary04/` chứa 6 mô hình glTF 2K và 2 bộ vật liệu PBR 2K tải từ API chính thức Poly Haven. **Powered by Poly Haven**. Tất cả asset trong bộ chọn dùng CC0: https://polyhaven.com/license. URL nguồn, mã băm MD5/SHA-256, kích thước và danh mục nằm trong `AssetLibrary04/manifest.json`; tổng 45 tệp nguồn, 54.153.511 byte.

Mô hình: potted_plant_01, potted_plant_02, fern_02, plastic_monobloc_chair_01, rollershutter_door, ceiling_fan. Vật liệu: painted_plaster_wall, plastered_wall_05. Không dùng sofa/cabinet cổ đã nghiên cứu vì chưa phù hợp bối cảnh. Đây là bộ thử nguồn, chưa giảm lưới/LOD hoặc áp lên Map03. Ảnh/file Asset_Audition04 là kiểm tra nhập riêng, không phải map được nâng cấp.

Các ảnh kiến trúc trên trang VTN/H&P được liên kết để tham khảo, không tải lại làm texture hay phân phối ảnh chụp của tác giả.

## Map03

- Mesh kiến trúc, nội thất, xe máy và đạo cụ do `Blender/build_map03.py` / `Blender/finish_map03.py` tạo, không tải mô hình bên ngoài.
- `Art/Map03/`: 21 ảnh albedo/normal/roughness gốc (7 họ vật liệu, 1024 px) và 3 ảnh vết nước alpha/normal/roughness (512 px) do mã NumPy/Pillow tạo. Roughness dùng giá trị vật liệu trong Unity; các map roughness đi kèm là nguồn dự phòng, chưa nối riêng vào shader Standard.
- Ảnh tham chiếu người dùng chỉ dùng định hướng kiến trúc, không chép thành texture.
- Map03 không dùng ảnh vữa bong tróc imagegen Bản 02 dưới đây. Shader VHS/mây/mắt được kế thừa và điều chỉnh mức hiệu ứng; shader gương và logic CCTV là mã dự án.
- Hình người/cơ thể là hình mẫu kiểm tra, không phải asset nhân vật hoàn thiện.

## Lịch sử Bản 02

## Vữa cũ bong tróc

- Tạo bằng công cụ **imagegen tích hợp**, không dùng API/CLI dự phòng.
- File nguồn đã sao chép vào dự án: `Unity/Assets/NgoHem/Art/lane_aged_plaster.png`.
- Không dựa trên ảnh chụp riêng tư hay tài nguyên trả phí. Ảnh người dùng cung cấp chỉ là tham chiếu bố cục/kiến trúc, không được dùng làm texture.
- Unity tạo `lane_plaster_normal.png` bằng TextureImporter từ bản sao ảnh nguồn.
- Các mesh, mặt tiền, căn hộ, đạo cụ và shader mây/mắt do mã dự án dựng; không tải asset nhân vật hoặc mô hình từ dịch vụ khác.

Prompt đã dùng nguyên văn:

> Use case: photorealistic-natural. Asset type: tileable game environment base-color material texture, square 2048x2048 or larger. Create a high-detail perfectly flat orthographic close-up of old Hanoi apartment exterior plaster: faded dirty ochre yellow and chalky grey lime paint, irregular layers of peeling paint, exposed fine sandy cement, hairline branching cracks, weathering, subtle dark green algae, long damp vertical seepage streaks. Material must be believable at human scale, with finely detailed granular surface and crisp small flakes. Soft uniform neutral overcast illumination, no directional light, no cast shadows, no perspective, no room or facade or windows or architecture, no objects, no text, no borders, no vignette, no collage. Seamlessly tileable edge-to-edge, irregular organic distribution, mostly calm weathered yellow-grey plaster with local chipped areas; avoid camouflage blobs or overly large brick patches. This is a material texture for a 3D horror game, not an environment illustration.
