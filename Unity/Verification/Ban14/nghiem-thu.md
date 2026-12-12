# Nghiệm thu Bản 14 — bảng mục 16

Project: `Unity` (Unity 6000.6.7f1).
Ảnh và báo cáo: `Verification/Ban14/` (chụp 21:25 ngày 10/12/2026, chạy bằng chế độ nền).
**Các ảnh này chụp trong chế độ soạn thảo, không phải lúc Play**, nên `RenderFixes14` chưa có tác dụng
(nó chỉ chạy khi vào game). Vì vậy bóng và bias trong ảnh là trạng thái trước khi sửa.

| # | Hạng mục | Ảnh bằng chứng | Đạt? | Ghi chú |
|---|---|---|---|---|
| 1 | Áo không đốm nâu | `shot_than_truoc_2125.png` | Chưa kết luận | Áo be đều trong ảnh soạn thảo, nhưng đốm chỉ hiện khi đèn pin chiếu — phải Play mới kiểm được |
| 2 | Mắt rõ tròng xanh | `shot_mat_can_2125.png` | **Đạt** | Thấy rõ tròng xanh, đồng tử đen, đốm sáng; giác mạc `M12_Cornea` queue 3000, alpha 0,05 |
| 3 | Cổ lọ đặc | `shot_co_ao_2125.png` | **Đạt** | Cổ lọ là ống len đen đặc, không thấy xuyên vào trong |
| 4 | Khoé môi sạch | `shot_mat_can_2125.png` | **Đạt** | Không còn mảng trắng ở hai khoé; pipeline tô 10 tam giác |
| 5 | Không dải trắng trên cổ | `shot_co_ao_2125.png` | **Đạt** | `Guard06_NeckSupport` dùng `M14_NeckSkin`, liền màu da cổ |
| 6 | Không vệt chéo trên má | `shot_dau_34_2125.png` | Chưa kết luận | Trong ảnh soạn thảo tóc vẫn đổ bóng (`Guard11_Hair*` Shadow = On vì `RenderFixes14` chỉ chạy khi Play) |
| 7 | Tóc không quét mặt | — | Chưa làm | Cần Play và quay video 20 giây (tóc có spring bone) |
| 8 | Gương nét, FPS trước/sau | — | Chưa làm | `diag-renderers.md` ghi `mirrorResolution = 768` (mức Vừa). Cần đặt 1024 trong Inspector ở 2 scene và đo FPS |
| 9 | Đèn pin không quả cầu | — | Chưa chụp | Mã đã đúng: quầng 0,06 m, phát sáng (2.2, 2.1, 1.95) |
| 10 | Tay áo FP thấy được | — | Chưa làm | Mã đã đúng: `StartsWith("Guard11_CoatSleeve")`, camera FP bật layer 30, đèn thu 20 % |
| 11 | Có bóng nhân vật | — | Chưa làm | `RenderFixes14` bật đổ bóng khi Play; ảnh soạn thảo không chứng minh được |
| 12 | HUD không cắt | — | Đã sửa mã, chưa chụp | `PlaytestShortcuts05.cs`: chữ co theo độ phân giải, đo chiều cao thật, cách mép dưới 36 px. Cần chụp ở 1280×720 và 1920×1080 |
| 13 | Hành lang B2 đủ chi tiết | — | Chưa làm | Chưa thêm đồ (mục B của kế hoạch) |
| 14 | UAL gốc | — | Chưa làm | Cần người dùng tải `UAL_Normalized.fbx` gốc từ Drive |

## Kiểm số đo (bản đánh giá 10/12)

Đã đối chiếu mã trong Ngo13 với bản đánh giá:

| Mục | Kết quả kiểm |
|---|---|
| Chuột không phụ thuộc FPS | ĐẠT. `lookFilter=45`, độ dời đổi ra độ/giây (`1.1667f*invDt`), sau đó `lookX=lookXVel*dt` — đúng một lần nhân dt |
| Độ trễ chuột | ĐẠT. Giá trị lưu trong scene `HanoiMap08_Cast12` cũng là `lookFilter: 45` nên không bị ghi đè về 26 |
| Cầu thang | ĐẠT. Ngưỡng hai tia 0,30 → 0,45 m; tốc độ `Lerp(1, 0.55, stairBlend)` chuyển trong 0,25 s |
| Dải ngang 16 cm ở cầu thang (⚠️) | **Chưa thấy collider**. Quét `Hanoi_Map07.blend` và `Hanoi_Map07_D1.blend`: không có object nào 4,05 × 0,16 m ở cao độ 1,2–2,0 m. Trong scene: 4.323 BoxCollider, nhưng không cái nào cỡ đó; collider bậc thang là 160 hộp `0,30 × 0,18 × 1,72`. Nhiều khả năng dải này chỉ là hình, không có va chạm. Vẫn phải đi thử F2 → tầng 3 để chắc |
| Biên dịch sau khi sửa `AlleyGame.cs` | ĐẠT. 0 lỗi (`n13compile3.log`) |
| Bản chạy `Windows/Ngo13.exe` | **CŨ**: dựng lúc 16:58, trước mọi sửa của Bản 14. Phải build lại thì các sửa mới có trong game |

## Build ngày 10/12 — 23:47

| Kiểm | Kết quả |
|---|---|
| Sao lưu bản cũ | `Ngo13/Windows_truoc_Ban14` — 443 MB, đủ file |
| Build | **Thành công.** `Build Finished, Result: Success.` + `NGO13_BUILD_OK`. Log: `Verification/Ban14/build-ban14.log` |
| Lỗi trong log | Lần 1 **hỏng**: `MissingReferenceException` ở `GarmentJoints13.cs:69` — đọc `mesh.blendShapeCount` **sau** khi `AlleyFinish.SaveMesh` đã huỷ mesh. Lần 2 sửa xong: 0 lỗi, 0 exception |
| Nội dung game mới | `Ngo13_Data/level0`, `sharedassets0.assets`, `Managed/Assembly-CSharp.dll` đều lúc 23:47, md5 **khác** bản sao lưu |
| `Ngo13.exe` | Vẫn 16:58 và md5 **giống** bản cũ. Bình thường: đây là stub khởi động, nội dung không đổi nên Unity không ghi lại. Bằng chứng bản mới nằm ở các file Data |
| `Ver11/Guard11.prefab` | 23:46 — bước hoàn thiện đã chạy |
| `HanoiMap08_Cast12.unity` | Vẫn `lookFilter: 45`, không mất giá trị |
| Sửa thêm để build chạy | `GarmentJoints13.cs`: đọc số blend shape trước khi gọi `SaveMesh` |

## 8 ảnh tĩnh ở 8 điểm (dựng lúc 00:20 ngày 11/12)

Ảnh: `Verification/Ban14/views/01…08*.png` (1280×720). Bản ghép xem nhanh: `views/contact_final.jpg`.
Toạ độ camera dò bằng `Ban14Probe` (xem `vi-tri.md`); ảnh dựng bằng `Ban14Shots8`.

**Giới hạn:** đây là ảnh dựng trong chế độ soạn thảo, **không phải ảnh chơi**. Không có đèn pin,
không có tự điều chỉnh sáng, gương chưa có ảnh phản chiếu (ô gương đen), không có chuyển động.
Vì vậy ảnh chấm được bố cục, vật liệu, mật độ đồ, ánh sáng tĩnh và lỗi hình học.

### Chấm theo 5 tiêu chí

**1. Độ cũ, bẩn kiểu tập thể — 2/5.** Tường chỉ có một lớp vữa phẳng, gần như không có vết.
Thiếu: vệt nước dưới cửa sổ, vệt ố vàng quanh ổ điện, sơn bong ở mép cầu thang, vết chân tường xám,
vá vữa lệch màu, vết dầu ở mũi bậc. Ở ảnh 01 và 02 các mảng tường lớn rất trơn và đều.

**2. Mật độ đồ vật — 3/5.** Ngõ có xe máy, thùng, điều hoà, cây, dây điện, chậu cây: đủ.
Nhưng: hành lang tầng 3 chỉ có **một chậu cây và một bảng tin** (ảnh 05, 06);
cầu thang trống hoàn toàn (ảnh 04); sân thượng và chiếu nghỉ không có gì; mép đường thiếu thùng rác,
bao nilon, ghế nhựa. Ảnh 03 phòng trực chỉ có bàn và 3 màn hình, thiếu giấy tờ, cốc, quạt, tủ hồ sơ.

**3. Ánh sáng đêm — 3/5.** Đèn đường ấm chiếu đúng chỗ, hành lang có đèn tuýp trắng, phòng trực có đèn bàn:
tốt. Ba lỗi: (a) trên mặt đường có **các vệt sáng trắng nhoè hình bầu dục** (ảnh 01, 02) trông như vũng sơn,
không giống vệt đèn; (b) cầu thang gần như tối đen, không thấy tay vịn (ảnh 04);
(c) trần hành lang tối dần về cuối, không có đèn nhấp nháy hay bóng đèn chết.

**4. Tỷ lệ so với người — 4/5.** Cửa 302 cao gần 2,24 m, hành lang rộng, bậc thang đúng nhịp.
Nhân vật cao 1,83 m đứng cạnh cửa và cột thấy đúng tầm (ảnh 08). Không thấy chỗ nào sai tỷ lệ rõ.

**5. Lỗi hiển thị — 3/5.** Không thấy thủng hình, không thấy z-fighting. Nhưng:
- tán cây ở ảnh 01 thưa và thô, lộ rõ đa giác;
- chữ trên bảng tin và biển hiệu chỉ là các vạch, không đọc được;
- vai áo nhân vật có đường sáng bất thường ở mép (ảnh 08);
- ô gương ở ảnh 07 đen hoàn toàn (do chưa chạy game, không phải lỗi).

### Việc nên sửa, xếp theo mức tác động

1. **Vệt sáng bầu dục trên đường** — tìm các decal/mesh phát sáng đó và tắt, hoặc đổi sang vệt đèn mờ đúng hướng.
2. **Cầu thang thiếu sáng** — thêm đèn ở chiếu nghỉ mỗi tầng, giữ tay vịn sáng để thấy đường.
3. **Tường quá sạch** — thêm vệt bẩn, ố, bong sơn ở chân tường và quanh cửa.
4. **Hành lang và phòng trực trống** — thêm đồ: xe đạp, thùng carton, chổi, giỏ, bảng số nhà, giấy tờ trên bàn.
5. **Tán cây thô** — tăng số lá hoặc thay bằng cụm lá chi tiết hơn ở khoảng cách gần.

## Việc còn lại, theo thứ tự
1. **Ảnh chơi thật (đèn pin, gương, chuyển động):** agent không chơi được, cần bạn chạy `CHAY_NGO13.cmd`.
   Ảnh tĩnh ở trên đã chấm được bố cục, vật liệu, ánh sáng tĩnh.
2. **Gương (mục 8, bước 6–7):** đặt `Mirror Resolution = 1024` trong Inspector ở 2 scene, đo FPS trước/sau.
3. **Play:** kiểm mục 1, 6, 7, 9, 11, 12 và quay video mục 7, 14.
4. **Mục 13:** thêm đồ hành lang B2.

## Ghi chú kỹ thuật

- Menu **Bản 11 › 1** báo "thay cho 0 nhân vật" là **đúng**: nhân vật trong scene đã tên `Guard11`,
  builder bỏ qua object có tên bắt đầu bằng `Guard11`. Prefab vẫn được dựng lại
  (42 renderer, 14 chuỗi vật lý, avatar hợp lệ) và ghi đè `Ver11/Guard11.prefab`.
- Ảnh gốc 1280×1280 vượt giới hạn xem ảnh; bản thu nhỏ tạo bằng `Verification/Ban14/resize_preview.py`.

