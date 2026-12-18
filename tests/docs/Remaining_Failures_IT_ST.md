# Các lỗi còn lại của IT và ST (cập nhật 17/12/2026)

Nguồn: IT = lượt chạy toàn bộ sau các sửa đổi (2303/2377 Pass, 70 case Failed). ST = lượt chạy lại 98 case Failed của Round 2 trên server 125.253.114.82 (91 case Failed). Các case từng Pass được mặc định giữ Pass.

## Phần 1. Integration Test (IT)

### Kết quả điều tra nhóm D (cập nhật sau khi sửa)

**Đã sửa, chạy lại Pass (5 case):**
| Case | Nguyên nhân | Cách sửa |
|---|---|---|
| IT_B9_032 | Lỗi app: tạo phiếu giao việc không gán ngày làm việc từ đồng hồ hệ thống, DB tự điền ngày thật | `WorkAllocationService`: `WorkDate = _clock.Today` |
| IT_B6_087 | Lỗi test: EF đang theo dõi yêu cầu cũ nên thêm yêu cầu trùng làm EF gỡ liên kết, DB không báo trùng | Thêm `Db.ChangeTracker.Clear()` ở đầu test |
| IT_B4_155, IT_B4_158 | Lỗi helper test: file mẫu có thêm sheet "NVL" và dòng hướng dẫn dài bị nhận nhầm là dòng tiêu đề | `OmFileAsync` chọn sheet "NVL của đơn", `FillSheet` ưu tiên ô tiêu đề đúng tên cột |
| IT_B3_165 | Dữ liệu DEMO còn trong DB làm lệch danh sách đơn giá chờ duyệt | Đưa tạm các đơn giá chờ duyệt khác sang "bị từ chối" trong transaction của ca (rollback cuối ca) |

**Lệch mã lỗi, hệ thống vẫn chặn đúng - đánh giá Pass theo chỉ đạo (không sửa):** IT_B4_034, IT_B4_040 (trả 409 thay vì 400/404), IT_B9_047 (409 `ALLOCATION_EXCEEDS_REQUIRED` thay vì `COMMON_DB_RULE`), IT_B9_129 (403 thay vì 409/400).

**Spec hoặc test cũ so với thiết kế mới (không sửa app):**
- IT_B3_167: đơn giá bị từ chối không hiện lý do khi đã có bản mới đã duyệt.
- IT_B3_049, 050, 052, 053, 060, IT_B4_123, 125, 162, IT_B3_179: thiết kế bìa/import mã hàng mới (bảng Nhóm bìa phải khai, sheet bìa khác).
- IT_B4_175: luật mới chặn tổng % mua NVL và % trả công từ 100% trở lên.
- IT_B6_088: danh sách NVL sắp về chỉ hiện dòng còn thiếu (OutstandingQty > 0).
- IT_B7_066: nhu cầu vải tính từ bìa (DEV-ALL-88), seed IT chưa có bìa.
- IT_B9_069: tham số `workerId` giả mạo làm danh sách rỗng (an toàn, không rò rỉ), Spec mong bỏ qua tham số.
- IT_B9_082: tự xác nhận sau 61 phút nay do job nền, test tắt job nền.
- IT_B9_084, IT_B9_165: số liệu "trên chuyền" tính theo số tổ đã nhận, không theo số công nhân may.
- IT_B11_065, 096: DB nay chặn tổ trưởng không thuộc tổ nên không dựng được tiền đề.
- IT_B11_087, 101: suất ăn chỉ cho người đã quẹt vân tay (`MEAL_NO_ATTENDANCE`).
- IT_B12_059: import lại bảng lương xóa file cũ thay vì giữ với IsCurrent = false.

**Chưa kết luận (chưa có thời gian):** IT_B4_150, 151 (ngày giao dự kiến phải trước hạn giao của đơn), IT_B7_033 (OnlyContain trên danh sách rỗng khi API từ chối), IT_B11_022, IT_B11_057, IT_B12_105 (import chi phí tháng chưa lưu file gốc vào Attachment: có thể là chức năng còn thiếu).
### A. App cố ý khác Spec / đang chờ chốt (giữ Failed theo quyết định "chỉ sửa lỗi thật") (18 case)

| Case | Test | Thông báo lỗi |
|---|---|---|
| IT_B1_089 | Batch1.B1EmployeeQueryTests.IT_B1_089_Manager_Detail_Hides_Account | Expected (account is null // account.Value.ValueKind == System.Text.Json.JsonValueKind.Null) to be True because Manager nhận Account = null. Body: {"success":true,"data":{"employeeId":399769,"employeeCode":"S0-WK01","fullName":"Công Nhân Một","gender":null,"dateOfBirth":null,"phone":null,"avatarUrl":null,"role":"Worker","roleName":"Công nhân","team… |
| IT_B3_074 | Batch3.B3OperationsTests.IT_B3_074_Second_Final_Step_Is_Rejected | Expected r.Code to be one of {400, 409} because 200 {"success":true,"data":21165,"message":"Đã lưu."}, but found 200. |
| IT_B3_075 | Batch3.B3OperationsTests.IT_B3_075_Update_To_Final_Step_While_Another_Exists_Is_Rejected | Expected r.Code to be one of {400, 409} because 200 {"success":true,"data":null,"message":"Đã lưu."}, but found 200. |
| IT_B3_169 | Batch3.B3CrossCheckTests.IT_B3_169_Failed_Operations_Leave_No_Audit_And_No_Partial_Data | Expected r.Code to be one of {400, 409} because 200 {"success":true,"data":20583,"message":"Đã lưu."}, but found 200. |
| IT_B6_109 | Batch6.B6AttachmentTests.IT_B6_109_New_Upload_Retires_Previous_Current_Photo | Expected old.IsCurrent to be False, but found True. |
| IT_B6_119 | Batch6.B6ConcurrencyTests.IT_B6_119_Concurrent_Uploads_Leave_One_Current_Attachment | Expected rows.Count(a => a.IsCurrent) to be 1 because vòng 0: đúng 1 ảnh hiện hành, but found 3. |
| IT_B6_125 | Batch6.B6ConcurrencyTests.IT_B6_125_Repeated_Rounds_Have_No_500_No_Leaks_No_Duplicates | Expected (CurrentAttAsync(up.MaterialReceiptId)).Count(a => a.IsCurrent) to be 1, but found 3. |
| IT_B7_027 | Batch7.B7WorkOrderWriteTests.IT_B7_027_Planned_Over_Ordered_Qty_Is_Rejected | Expected r.Code to be one of {400, 409} because 200 {"success":true,"data":{"workOrderId":9669,"workOrderCode":"LC-20261124-001","orderId":92265,"orderCode":"DH-B7-02","productId":60126,"productCode":"SP001","cuttingTeamId":107746,"cuttingTeamCode":"T_CUT02","sourceRequestId":null,"dueDate":"2026-12-01","status":"OPEN","note":"Cắt đợt 2","createdAt… |
| IT_B7_038 | Batch7.B7WorkOrderWriteTests.IT_B7_038_Order_Must_Be_In_Production | Expected r.Code to be one of {400} because 200 {"success":true,"data":{"workOrderId":9856,"workOrderCode":"LC-20261124-001","orderId":92470,"orderCode":"DH-0001","productId":60216,"productCode":"SP001","cuttingTeamId":107956,"cuttingTeamCode":"T_CUT02","sourceRequestId":null,"dueDate":"2026-12-01","status":"OPEN","note":"Cắt đợt 2","createdAt":"202… |
| IT_B7_042 | Batch7.B7ConcurrencyTests.IT_B7_042_Parallel_Create_Cannot_Exceed_Ordered_Qty | Expected results.Count(IsSuccess) to be 1 because đúng 1 request thắng. 200 {"success":true,"data":{"workOrderId":8867,"workOrderCode":"LC-20261124-002","orderId":82902,"orderCode":"DH-C7-163c1481da","productId":54285,"productCode":"SP001","cuttingTeamId":97109,"cuttingTeamCode":"T_CUT01","sourceRequestId":null,"dueDate":"2026-12-01","status":"OPEN… |
| IT_B7_078 | Batch7.B7CuttingLayTests.IT_B7_078_Cut_Over_Plan_Is_Rejected | Expected r.Code to be one of {400, 409} because 200 {"success":true,"data":{"cuttingLayId":4276,"workOrderId":9260,"workOrderCode":"LC-B7-02","workDate":"2026-11-24","shiftCode":"MORNING","laySequence":2,"fabrics":[{"materialId":77125,"materialCode":"V-0001","materialName":"Kaki","materialColor":"Đen","usedM":45.50}],"sizeSummary":"M:11","note":"Bà… |
| IT_B7_133 | Batch7.B7ConcurrencyTests.IT_B7_133_Repeated_Races_Never_Return_500_Or_Break_Invariants | Expected results.Count(IsSuccess) to be 1 because đúng 1 request thắng. 200 {"success":true,"data":{"workOrderId":8971,"workOrderCode":"LC-20261124-001","orderId":82988,"orderCode":"DH-C7-3f0d126367","productId":54306,"productCode":"SP001","cuttingTeamId":97158,"cuttingTeamCode":"T_CUT01","sourceRequestId":null,"dueDate":"2026-12-01","status":"OPEN… |
| IT_B8_124 | Batch8.B8StocktakeTests.IT_B8_124_Put_Pending | Expected r.Code to be one of {409, 400} because 200 {"success":true,"data":{"stocktakeId":290,"stocktakeCode":"KK-B8-8a12d547ae","warehouseType":"MATERIAL","scope":"Kho vải","stocktakeDate":"2026-11-24","status":"PENDING_APPROVAL","returnReason":null,"createdAt":"2026-11-24T08:00:00+07:00","approvedAt":null,"lines":[{"stocktakeLineId":463,"material… |
| IT_B9_129 | Batch9.B9DefectTests.IT_B9_129_Update_After_Deadline | Expected r.Code to be one of {409, 400} because 403 {"success":false,"errorCode":"PRODUCTION_EDIT_DEADLINE_PASSED","message":"Đã quá 24 giờ kể từ lúc lập phiếu, tổ trưởng không sửa / hủy được. Liên hệ Quản đốc."}, but found 403. |
| IT_B9_151 | Batch9.B9QcTests.IT_B9_151_Above_Sewn | Expected r.Code to be one of {400, 409} because 200 {"success":true,"data":4301,"message":"Đã lưu đợt QC."}, but found 200. |
| IT_B11_019 | Batch11.B11AgentTests.Snapshot_Rejected(caseId: "IT_B11_019", nameLength: 3, alt: "409:COMMON_DUPLICATE") | Thực tế 200 "Đã lưu."; kỳ vọng 400 / 409:COMMON_DUPLICATE |
| IT_B11_109 | Batch11.B11RequestCreateTests.IT_B11_109_Create_Spare_Parts | Expected (AuditedAfter(audit)) to be True, but found False. |
| IT_B12_017 | Batch12.B12OrderPaymentTests.IT_B12_017_Order_Not_Delivered | Thực tế 200 "Đã lưu giá trị chốt của đơn hàng."; kỳ vọng 400 / 409 |

### B. Spec hoặc test cũ so với app mới (19 case)

| Case | Test | Thông báo lỗi |
|---|---|---|
| IT_B2_020 | Batch2.B2CustomerTests.IT_B2_020_Create_Customer_Succeeds_And_Is_Audited | Expected r.Data.ValueKind to be JsonValueKind.Object {value: 1}, but found JsonValueKind.Number {value: 4}. |
| IT_B2_167 | Batch2.B2ProductExcelTests.IT_B2_167_Import_Replace_Deletes_Unused_And_Retires_Used_Components | Expected B1Json.Int(r.Data, "removed") to be 2, but found 1. |
| IT_B3_015 | Batch3.B3RbacTests.IT_B3_015_Route_Casing_And_Kebab(caseId: "IT_B3_015", url: "/api/v1/ADMIN/PieceRates", kebab: False) | Expected r.Code to be 200 because 404 , but found 404 (difference of 204). |
| IT_B3_049 | Batch3.B3ProductImportTests.IT_B3_049_Check_Reports_Existing_And_New_Product_Without_Writing | Expected B1Json.Str(FindBy(r.Data, "productCode", "SP400")!.Value, "action") to be one of {"New", "Pending"}, but found "Error". |
| IT_B3_050 | Batch3.B3ProductImportTests.IT_B3_050_Check_Order_Materials_Reports_Missing_Material_And_Negative_Qty | Expected B1Json.Str(FindBy(r.Data, "materialCode", "V-9999", skip: B1Json.Prop(r.Data, "missingMaterials")!.Value)!.Value, "action") to be the same string, but they differ at index 0: ↓ (actual) "NewMaterial" "Error" ↑ (expected). |
| IT_B3_052 | Batch3.B3ProductImportTests.IT_B3_052_Preview_Order_Marker_Does_Not_Touch_Db | Expected B1Json.Str(B1Json.Prop(r.Data, "orderMarkers")!.Value.EnumerateArray().Single(), "action") to be "New" with a length of 3, but "Error" has a length of 5, differs near "Err" (index 0). |
| IT_B3_053 | Batch3.B3ProductImportTests.IT_B3_053_Import_Order_Marker_Stores_Marker_And_Ratios | Expected r.Code to be 200 because 400 {"success":false,"errorCode":"SPEC_IMPORT_INVALID","message":"File còn dòng lỗi nên chưa lưu gì. Dòng 1: Nhóm bìa 2 chưa khai ở mã hàng (bảng Nhóm bìa)."}, but found 400 (difference of 200). |
| IT_B3_060 | Batch3.B3ProductImportTests.IT_B3_060_Order_Markers_Without_OrderId_Are_Skipped | Expected r.Code to be 200 because 400 {"success":false,"errorCode":"SPEC_IMPORT_INVALID","message":"File không có thay đổi nào hợp lệ để nhập."}, but found 400 (difference of 200). |
| IT_B3_063 | Batch3.B3ProductImportTests.IT_B3_063_Replace_Removes_Unused_And_Retires_Used_Components | Expected B1Json.Int(r.Data, "removed") to be 2, but found 1. |
| IT_B4_017 | Batch4.B4CustomerOrderCreateUpdateTests.IT_B4_017_NextCode_Is_Suggestion_Only | Expected code to match regex "^DH-\d+$", but "DH2611-002" does not match. |
| IT_B4_071 | Batch4.B4CustomerOrderQueryTests.IT_B4_071_OrderLookups_Never_Expose_Price(caseId: "IT_B4_071", who: "accountant") | Expected ids {85462, 85463, 85465} to not contain {85462, 85464, 85465, 85466}, but found {85462, 85465}. |
| IT_B5_013 | Batch5.B5RbacTests.IT_B5_013_Route_Casing_And_Kebab | Expected upper.Code to be 200 because 404 , but found 404 (difference of 204). |
| IT_B7_127 | Batch7.B7CrossCheckTests.IT_B7_127_Progress_Is_Identical_Across_Prefixes_And_Matches_View | Expected (ViewAsync(K.Wol3.WorkOrderLineId)) to be equal to { Item1 = 40, Item2 = 40 }, but found { Item1 = 40, Item2 = 10 }. |
| IT_B8_040 | Batch8.B8IssueReceiveTests.IT_B8_040_Reject_Issue | Expected (Q(db => db.Requests.AsNoTracking().SingleAsync(x => x.RequestId == rq.RequestId))).Status not to be "COMPLETED" because [?] R1 mở lại. |
| IT_B8_069 | Batch8.B8ReturnTests.IT_B8_069_Returnable_Lists_Held_Items | Expected Qty(K.M1.MaterialId) to be 100M because {"success":true,"data":[],"message":null}, but found <null>. |
| IT_B8_096 | Batch8.B8InventoryTests.IT_B8_096_Team_Holdings | Expected m1 not to be empty because {"success":true,"data":[],"message":null}. |
| IT_B9_122 | Batch9.B9DefectTests.IT_B9_122_Limit | Expected (LimitAsync()) to be less than or equal to 30, but found 100 (difference of 70). |
| IT_B11_025 | Batch11.B11AttendanceTests.IT_B11_025_Sessions | Expected r.Items() to contain only items matching (Str(e, "status") == "SUCCEEDED"), but {{"syncSessionId":308,"source":"RjSync","startedAt":"2026-12-12T00:50:59+07:00","finishedAt":"2026-12-12T00:50:59+07:00","lastSourceRecordId":null,"recordsReceived":1000,"recordsInserted":1000,"status":"Succeeded","errorMessage":null,"fileName":null}, {"syncSes… |
| IT_B11_040 | Batch11.B11AttendanceTests.IT_B11_040_From_Approved_Request | Expected (ReqRow(r7.RequestId)).Status to be the same string, but they differ at index 0: ↓ (actual) "APPROVED" "COMPLETED" ↑ (expected). |

### C. Không ổn định (chạy lẻ Pass) (2 case)

| Case | Test | Thông báo lỗi |
|---|---|---|
| IT_B2_177 | Batch2.B2ProductExcelTests.IT_B2_177_Import_Oversized_Or_Corrupt_File_Is_Rejected | System.Threading.Tasks.TaskCanceledException : The operation was canceled. ---- System.Net.Http.HttpRequestException : Error while copying content to a stream. -------- System.IO.IOException : ------------ System.IO.IOException : The client aborted the request. |
| IT_B9_107 | Batch9.B9OutputTests.IT_B9_107_Grid | Expected r.Body "{"success":true,"data":{"workDate":"2026-11-24","shiftCode":"MORNING","orderLineId":95483,"sewingTeamId":97599,"receivedFromWarehouse":100,"rows":[{"operationId":21235,"operationCode":"CD-8e0d1319f4","operationName":"Công đoạn CD-8e0d1319f4","workerId":382667,"workerCode":"S0-WK01","workerName":"Công Nhân Một","outputRecordId":826,… |

### D. Chưa điều tra, có thể có lỗi thật (31 case)

| Case | Test | Thông báo lỗi |
|---|---|---|
| IT_B3_165 | Batch3.B3PieceRatesTests.IT_B3_165_Accountant_Filters_By_Status | Expected pending.Items().Select(i => B1Json.Int(i, "pieceRateId")!.Value) to be a collection with 2 item(s), but {15544, 15541, 11, 10} contains 2 item(s) more than {15541, 15544}. With configuration: - Use declared types and members - Compare enums by value - Compare tuples by their properties - Compare anonymous types by their properties - Compar… |
| IT_B3_167 | Batch3.B3PieceRatesTests.IT_B3_167_Operation_List_Carries_Rate_Info | Expected op2.GetRawText() "{"operationId":20811,"productId":54080,"productCode":"SP001","operationCode":"CD02","operationName":"Công đoạn CD02","stationSequence":2,"skillLevel":null,"standardTimeSec":null,"teamType":"Sewing","isFinalStep":false,"status":"Active","currentRate":null,"nextRate":{"pieceRateId":15551,"rate":2000.00,"effectiveDate":"2026… |
| IT_B3_179 | Batch3.B3DeltaTests.IT_B3_179_Preview_With_Error_Row_Has_No_Rates | Expected HasProblem(r) to be True because {"success":true,"data":{"sheetName":"May","sheetNames":["May"],"productText":null,"newCount":2,"updateCount":0,"unchangedCount":0,"errorCount":1,"productHasFinalStep":false,"rateNewCount":0,"rateUpdateCount":0,"rateUnchangedCount":0,"rateSkippedCount":0,"rows":[{"rowNumber":1,"stt":1,"operationCode":"OP01",… |
| IT_B4_034 | Batch4.B4CustomerOrderCreateUpdateTests.IT_B4_034_Unknown_Or_Discontinued_Customer_Is_Rejected | Expected r.Code to be one of {400, 404} because 409 {"success":false,"errorCode":"COMMON_NOT_FOUND","message":"Khách hàng không tồn tại."}, but found 409. |
| IT_B4_040 | Batch4.B4CustomerOrderCreateUpdateTests.IT_B4_040_Unknown_Or_Discontinued_Product_Is_Rejected | Expected r.Code to be one of {404, 400} because 409 {"success":false,"errorCode":"PRODUCT_NOT_ACTIVE","message":"Mã hàng #1087262 đã ngừng sản xuất."}, but found 409. |
| IT_B4_123 | Batch4.B4OrderMarkerTests.IT_B4_123_Import_Preview_Does_Not_Write | Expected B1Json.Bool(r.Data, "canImport") to be True, but found False. |
| IT_B4_125 | Batch4.B4OrderMarkerTests.IT_B4_125_Import_Replace_Removes_Markers_Missing_From_File | Expected keep.Code to be 200 because 400 {"success":false,"errorCode":"SPEC_IMPORT_INVALID","message":"File không có thay đổi nào hợp lệ để nhập."}, but found 400 (difference of 200). |
| IT_B4_150 | Batch4.B4OrderMaterialTests.Delivery_Count_Must_Match_Dates(caseId: "IT_B4_150", count: -1, dates: 0, expected: "400") | Expected (DsdAsync(D.Od1.OrderId)) to contain only items matching (Convert(x.SeqNo, Int32) >= 1), but the collection is empty. |
| IT_B4_151 | Batch4.B4OrderMaterialTests.Delivery_Dates_Are_Validated(caseId: "IT_B4_151", kind: "duplicate") | Expected r.Code to be 200 because 400 {"success":false,"errorCode":"WAREHOUSE_INVALID_REFERENCE","message":"Ngày dự kiến giao không được sau hạn giao của đơn hàng (24/12/2026)."}, but found 400 (difference of 200). |
| IT_B4_155 | Batch4.B4OrderMaterialTests.IT_B4_155_Import_Preview_Does_Not_Write | Expected B1Json.Prop(r.Data, "rows")!.Value.EnumerateArray().Select(x => B1Json.Str(x, "action")) to contain only items matching B4OrderMaterialTests.Actions.Contains(a), but {"Error", "Error", "Error", "Error"} do(es) not match. |
| IT_B4_158 | Batch4.B4OrderMaterialTests.IT_B4_158_Import_Creates_Rows_With_Computed_Columns | Expected r.Code to be 200 because 400 {"success":false,"errorCode":"ORDER_MATERIAL_IMPORT_INVALID","message":"File còn dòng lỗi nên chưa lưu gì. Dòng 4: Mã NVL \"V-KATE-TR\" không có trong danh mục NVL. Dòng 5: Mã NVL \"T-CHI-TR\" không có trong danh mục NVL. Dòng 6: Mã NVL \"T-NHAN-DET\" không có trong danh mục NVL. Dòng 7: Mã NVL \"T-NUT-4L\" khô… |
| IT_B4_162 | Batch4.B4OrderMaterialTests.IT_B4_162_Replace_Keeps_Blocked_Row_And_Removes_Others | Expected B1Json.Prop(preview.Data, "blocked")!.Value.EnumerateArray().Select(x => x.GetString()) {empty} to contain "V-0001". |
| IT_B4_175 | Batch4.B4DeltaTests.IT_B4_175_Hundred_Budget_Percents_Are_Stored | Expected r.Code to be one of {200, 201} because 400 {"success":false,"errorCode":"COMMON_VALIDATION","message":"Dữ liệu không hợp lệ.","errors":{"laborBudgetPercent":["Tổng % mua NVL và % trả công phải nhỏ hơn 100% để công ty có lãi."]}}, but found 400. |
| IT_B6_087 | Batch6.B6ShortDeliveryTests.IT_B6_087_Db_Rejects_Second_ShortDelivery_For_Same_Receipt | Expected a <Microsoft.EntityFrameworkCore.DbUpdateException> to be thrown because UX_Request_Receipt: mỗi phiếu nhập gốc tối đa 1 yêu cầu thiếu giao, but no exception was thrown. |
| IT_B6_088 | Batch6.B6ListIncomingTests.IT_B6_088_Incoming_Materials_Matches_Outstanding_From_Db | System.InvalidOperationException : Sequence contains no matching element |
| IT_B7_033 | Batch7.B7WorkOrderWriteTests.DueDate_Boundary(caseId: "IT_B7_033", kind: "min", expected: "400") | Expected created to contain only items matching (w.DueDate.Year > 1), but the collection is empty. |
| IT_B7_066 | Batch7.B7WorkOrderReadTests.IT_B7_066_WarehouseKeeper_Reads_Fabrics_And_Fabric_Needs | Expected item.ValueKind not to be JsonValueKind.Undefined {value: 0} because vải MA1 phải có nhu cầu theo màu Đen / size M, but it is. |
| IT_B9_032 | Batch9.B9AllocationTests.IT_B9_032_Handover | Expected (a.MovementType, a.Status, a.Quantity, a.SewingTeamId, a.WorkDate, a.ConfirmedQty) to be equal to { Item1 = "HANDOVER", Item2 = "PENDING", Item3 = 30, Item4 = 108014, Item5 = <2026-11-24>, Item6 = <null> }, but found { Item1 = "HANDOVER", Item2 = "PENDING", Item3 = 30, Item4 = 108014, Item5 = <2026-12-17>, Item6 = <null> }. |
| IT_B9_047 | Batch9.B9ConcurrencyTests.IT_B9_047_Concurrent_Handover_Cannot_Exceed_Received | Expected res.Where(r => !IsSuccess(r)) to contain only items matching ((r.Code == 409) AndAlso (r.ErrorCode == "COMMON_DB_RULE")) because 200 {"success":true,"data":{"workAllocationId":2294,"workDate":"2026-12-17","movementType":"HANDOVER","sewingTeamId":99363,"teamCode":"T_SEW01","workerId":388156,"workerCode":"S0-WK01","workerName":"Công Nhân Một… |
| IT_B9_069 | Batch9.B9ConfirmTests.Worker_Sees_Only_Own(caseId: "IT_B9_069", spoof: True) | Expected IdSet(r, "workAllocationId") {empty} to contain 2224. |
| IT_B9_082 | Batch9.B9ConfirmTests.IT_B9_082_Auto_Confirm_After_61_Minutes | Expected JStr(item, "status") to be equivalent to the same string because {"success":true,"data":{"items":[{"workAllocationId":2231,"workDate":"2026-11-24","movementType":"HANDOVER","sewingTeamId":96690,"teamCode":"T_SEW01","workerId":379627,"workerCode":"S0-WK01","workerName":"Công Nhân Một","orderLineId":94579,"orderCode":"DH-B9-1-6df532b811","pr… |
| IT_B9_084 | Batch9.B9ConfirmTests.IT_B9_084_Piece_Holdings | Expected r.Body "{"success":true,"data":[{"sewingTeamId":96645,"teamCode":"T_SEW01","orderLineId":94534,"orderId":82446,"orderCode":"DH-B9-1-17d0103723","productCode":"SP001","color":"Đen","sizeCode":"M","receivedQty":100,"finishedQty":0,"scrapQty":0,"onLineQty":100}],"message":null}" to contain "20754". |
| IT_B9_165 | Batch9.B9QcTests.IT_B9_165_On_Line | Expected r.Body "{"success":true,"data":{"sewingTeamId":96240,"orderLineId":94270,"received":100,"finished":0,"scrap":0,"onLine":100},"message":null}" to contain ":17". |
| IT_B11_022 | Batch11.B11AgentTests.IT_B11_022_Heartbeat | Expected JStr(after.Data, "lastSucceededAt") not to be "2026-12-12T00:50:59+07:00". |
| IT_B11_057 | Batch11.B11AttendanceTests.IT_B11_057_Bad_Row | Expected logs.Select(x => x.AttendanceCode) to be a collection with 2 item(s), but {1001, 1002, 1003} contains 1 item(s) more than {1001, 1003}. With configuration: - Use declared types and members - Compare enums by value - Compare tuples by their properties - Compare anonymous types by their properties - Compare records by their members - Include… |
| IT_B11_065 | Batch11.B11AttendanceTests.IT_B11_065_Leader_Without_Team | Không tạo được tiền đề tl_nt (tổ trưởng chưa gán tổ), DB chặn: Tổ trưởng / tổ phó phải thuộc một tổ cắt hoặc tổ may. |
| IT_B11_087 | Batch11.B11MealTests.IT_B11_087_Members | Expected members.Select(e => JInt(e, "employeeId")) {empty} to contain {389119, 389128}, but could not find {389119, 389128}. |
| IT_B11_096 | Batch11.B11MealTests.IT_B11_096_Leader_Without_Team | Không tạo được tiền đề tl_nt (tổ trưởng chưa gán tổ), DB chặn: Tổ trưởng / tổ phó phải thuộc một tổ cắt hoặc tổ may. |
| IT_B11_101 | Batch11.B11ConcurrencyTests.IT_B11_101_Concurrent_Meal_Registration | Expected res.Count(IsSuccess) to be greater than or equal to 1 because 400 {"success":false,"errorCode":"MEAL_NO_ATTENDANCE","message":"Chưa có chấm công hôm nay nên chưa có suất ăn. Chỉ người đã quẹt vân tay mới được tick."} / 400 {"success":false,"errorCode":"MEAL_NO_ATTENDANCE","message":"Chưa có chấm công hôm nay nên chưa có suất ăn. Chỉ người … |
| IT_B12_059 | Batch12.B12PayrollImportTests.IT_B12_059_Reimport | Expected (Files("PAYROLL", id)).Select(f => f.IsCurrent).OrderBy(x => x) to be equal to {False, True}, but {True} contains 1 item(s) less. |
| IT_B12_105 | Batch12.B12MonthlyCostTests.IT_B12_105_Import | Expected (Files("ACCOUNTING_PERIOD", period.PeriodId)) {empty} to have an item matching (x.Purpose == "IMPORT_FILE"). |

## Phần 2. System Test (ST) - 91 case Failed

Nhóm nguyên nhân đã nhận ra (mới xem ảnh lỗi một số case, chưa phân tích từng case): (1) ô số lượng tự kéo về mức tối thiểu khi rời ô nên không báo lỗi khi nhập 0 hoặc quá ngưỡng, đây là thiết kế cố ý; (2) nội dung thông báo khác đặc tả; (3) không dựng được dữ liệu hoặc thiếu chức năng trên giao diện; (4) test chưa khớp giao diện hiện tại. ST_M11_002 lúc Pass lúc Failed.


### Module 1 (3 case)

| Case | Thông báo lỗi |
|---|---|
| ST_M1_002 | System.TimeoutException : Timeout 30000ms exceeded while waiting for event "Response" ---- System.TimeoutException : Timeout 30000ms exceeded while waiting for event "Response" |
| ST_M1_007 | Microsoft.Playwright.PlaywrightException : Locator expected to be visible Call log: - - LocatorAssertions.ToBeVisibleAsync with timeout 10000ms - - waiting for Locator(".ant-alert-error") |
| ST_M1_027 | Expected string to be the same string, but they differ at index 7: ↓ (actual) "Mã NV: FmpembfKT" "Mã NV: ST_AUTO_41230…" ↑ (expected). |

### Module 2 (5 case)

| Case | Thông báo lỗi |
|---|---|
| ST_M2_005 | Microsoft.Playwright.PlaywrightException : Locator expected to be visible Call log: - - LocatorAssertions.ToBeVisibleAsync with timeout 10000ms - - waiting for GetByRole(AriaRole.Dialog, new() { NameRegex = new Regex("^Thêm\\ nhân\\ viên\\ văn\\ phòng") }).GetByText("Họ tên chỉ gồm chữ cái") |
| ST_M2_023 | Microsoft.Playwright.PlaywrightException : Locator expected to be visible Call log: - - LocatorAssertions.ToBeVisibleAsync with timeout 10000ms - - waiting for Locator(".ant-message-notice").Filter(new() { HasText = "Đã lưu." }) |
| ST_M2_025 | Microsoft.Playwright.PlaywrightException : Locator expected to be visible Call log: - - LocatorAssertions.ToBeVisibleAsync with timeout 10000ms - - waiting for Locator(".ant-message-notice").Filter(new() { HasText = "Đã lưu." }).First |
| ST_M2_027 | Microsoft.Playwright.PlaywrightException : Locator expected to be visible Call log: - - LocatorAssertions.ToBeVisibleAsync with timeout 10000ms - - waiting for GetByRole(AriaRole.Dialog, new() { NameRegex = new Regex("^Thêm\\ bậc") }).GetByText("Chỉ gồm chữ và số, tối đa 5 ký tự.") |
| ST_M2_033 | System.TimeoutException : Timeout 15000ms exceeded. =========================== logs =========================== waiting for navigation until "Load" ============================================================ ---- System.TimeoutException : Timeout 15000ms exceeded. |

### Module 3 (4 case)

| Case | Thông báo lỗi |
|---|---|
| ST_M3_011 | System.TimeoutException : Timeout 15000ms exceeded while waiting for event "Response" ---- System.TimeoutException : Timeout 15000ms exceeded while waiting for event "Response" |
| ST_M3_013 | Expected string "{"productId":34,"operationName":"ST_AUTO_ cong doan ST_AUTO_CD05950","operationCode":"ST_AUTO_CD05950","stationSequence":1,"skillLevel":3,"standardTimeSec":125,"teamType":"Sewing","isFinalStep":false,"groupName":"ST_AUTO_ May tay 05951","componentIds":[142]}" to contain ""standardTimeSec":12.5" because payload gửi {"productId":34,"operationName":"ST_AUTO_ cong doan ST_AUTO_CD05950","operationCode":"ST_AUTO_CD05950","stationSequence":1,"skillLevel":3,"standardTimeSec":125,"teamType":"Sewing","isFinalStep":false,"groupName":"ST_AUTO_ May tay 05951","componentIds":[142]}. |
| ST_M3_014 | System.InvalidOperationException : SAI: CD#1 không báo lỗi pattern (ô tự bỏ ký tự #) [Locator expected to be visible] / Thứ tự='0' không báo lỗi [Locator expected to be visible] / Thứ tự='32768' không báo lỗi [Locator expected to be visible] / Bậc (1-9)='0' không báo lỗi [Locator expected to be visible] / Bậc (1-9)='10' không báo lỗi [Locator expected to be visible] / TG chuẩn (giây)='0' không báo lỗi [Locator expected to be visible] |
| ST_M3_018 | System.InvalidOperationException : SAI: không hiện gợi ý ngày hiệu lực đã qua (pastDateHint) [Locator expected to be visible] |

### Module 4 (2 case)

| Case | Thông báo lỗi |
|---|---|
| ST_M4_007 | System.InvalidOperationException : SAI: đơn giá nhập '-1' không bị chặn [Locator expected to be visible] / đơn giá nhập '100000000,01' không bị chặn [Locator expected to be visible] / đơn giá nhập '1500,555' không bị chặn [Locator expected to be visible] / SL nhập '1,5' không bị chặn [Locator expected to be visible] |
| ST_M4_012 | System.InvalidOperationException : SAI: nút bị disable nhưng không thấy hint 'Chưa nhận NVL nào…' [Locator expected to be visible] |

### Module 5 (3 case)

| Case | Thông báo lỗi |
|---|---|
| ST_M5_002 | System.InvalidOperationException : SAI: email 'ncc@' không báo 'Email không hợp lệ.' [Locator expected to be visible] |
| ST_M5_007 | Microsoft.Playwright.PlaywrightException : Locator expected to be visible Call log: - - LocatorAssertions.ToBeVisibleAsync with timeout 5000ms - - waiting for GetByRole(AriaRole.Dialog).First.GetByRole(AriaRole.Button, new() { Name = "Hủy đơn mua", Exact = true }) |
| ST_M5_011 | System.InvalidOperationException : SAI: ảnh thứ 6 không bị chặn (giao diện cho tải tối đa 20 ảnh) [Locator expected to be disabled] |

### Module 6 (21 case)

| Case | Thông báo lỗi |
|---|---|
| ST_M6_004 | System.InvalidOperationException : SAI: khổ 0: không báo lỗi FE / Lưu không disabled [Locator expected to be visible] |
| ST_M6_011 | System.InvalidOperationException : SAI: nút Lưu không disabled [Locator expected to be disabled] |
| ST_M6_012 | System.InvalidOperationException : SAI: Số cần 100.000.001 không bị chặn ở FE [Locator expected to be visible] |
| ST_M6_014 | System.InvalidOperationException : SAI: nút lưu không disabled [Locator expected to be disabled] |
| ST_M6_017 | System.InvalidOperationException : SAI: thiếu 'Đã lưu 2/5 dòng, dòng tiếp theo lỗi: …' [Locator expected to be visible] / sau lưu: dòng 1–2 đổi, dòng 3–5 giữ cũ — sai [Expected collection to be equal to {11M, 11M, 10M, 10M, 10M}, but {10.000M, 10.000M, 10.000M, 10.000M, 10.000M] |
| ST_M6_021 | System.InvalidOperationException : SAI: không hiện hộp 'Xác nhận tạo đơn mua?' [Locator expected to be visible] / WK không thấy NVL ST_AUTO_121705993 ở tab 'Mua nhà cung cấp' [Locator expected to be visible] |
| ST_M6_022 | System.InvalidOperationException : SAI: không hiện hộp 'Xác nhận tạo đơn mua?' [Locator expected to be visible] |
| ST_M6_024 | System.InvalidOperationException : SAI: không hiện hộp 'Xác nhận tạo đơn mua?' [Locator expected to be visible] |
| ST_M6_026 | System.InvalidOperationException : SAI: phiếu không ở trạng thái 'Chờ xác nhận' / nguồn 'Khách cấp' / sai ngày [Locator expected to contain text 'Khách cấp'] |
| ST_M6_031 | System.InvalidOperationException : SAI: số thiếu không phải 5 [Locator expected to be visible] |
| ST_M6_045 | System.InvalidOperationException : SAI: WK không thấy dòng ở tab 'Giao bù' kèm ngày dự kiến [Locator expected to contain text '27/12/2026'] |
| ST_M6_051 | System.TimeoutException : Timeout 15000ms exceeded. Call log: - - waiting for GetByRole(AriaRole.Row).Filter(new() { HasText = "YC261217-016" }).First.GetByRole(AriaRole.Button, new() { Name = "Xem" }) |
| ST_M6_059 | System.TimeoutException : Timeout 15000ms exceeded. Call log: - - waiting for Locator(".ant-select-dropdown:visible .ant-select-item-option").Filter(new() { HasText = "ST_AUTO_121706008" }).First |
| ST_M6_062 | System.InvalidOperationException : SAI: Tổ nhận / Đơn hàng không tự điền và khóa [Locator expected to be visible] / 'Đề xuất số cấp' không thêm dòng vải [Timeout 15000ms exceeded.] / không có toast thành công [Locator expected to be visible] / sau F5 phiếu không gắn lệnh cắt / tổ [Locator expected to contain text 'LC-20261217-055'] |
| ST_M6_063 | System.InvalidOperationException : SAI: đơn xin chưa được xử lý (trạng thái Approved) [Expected string not to be "Approved".] |
| ST_M6_065 | System.InvalidOperationException : SAI: thiếu thông báo yêu cầu nhập số cấp [Locator expected to be visible] |
| ST_M6_066 | System.InvalidOperationException : SAI: sau F5 phiếu không đủ 50 dòng [Locator expected to be visible] |
| ST_M6_069 | System.InvalidOperationException : SAI: thiếu 'Số nhận khác số cấp, vui lòng nhập lý do.' [Timeout 15000ms exceeded.] / 51 > số cấp 50,5 không bị chặn [Expected string not to be "51".] |
| ST_M6_077 | System.InvalidOperationException : SAI: không điền sẵn 10,5 [Locator expected to have value '10,5'] / chi tiết không đủ 2 dòng đúng số [Locator expected to be visible] |
| ST_M6_083 | System.InvalidOperationException : SAI: thiếu 'Số đếm khác số trả, vui lòng nhập lý do.' [Timeout 15000ms exceeded.] / 12 > số trả 10,5 không bị chặn [Expected string not to be "12".] |
| ST_M6_090 | System.InvalidOperationException : SAI: không về đăng nhập / không báo hết phiên [Locator expected to be visible] |

### Module 7 (9 case)

| Case | Thông báo lỗi |
|---|---|
| ST_M7_002 | System.InvalidOperationException : SAI: 101: nút Lưu không bị disabled-khóa như đặc tả [Locator expected to be disabled] |
| ST_M7_003 | System.InvalidOperationException : SAI: không khai được 2 chi tiết cắt lẻ trùng nhau (ô Chi tiết không có lựa chọn) [Timeout 15000ms exceeded.] / thiếu toast duplicateExtra [Locator expected to be visible] |
| ST_M7_004 | System.InvalidOperationException : SAI: thiếu Alert 'Không đủ vải cho lệnh cắt' / 'Vải không đủ rộng để cắt' [Locator expected to be visible] |
| ST_M7_005 | System.InvalidOperationException : SAI: lệnh thứ 2 không hiện lỗi BE rõ ràng [Locator expected to be visible] |
| ST_M7_008 | System.InvalidOperationException : SAI: thiếu SL không báo 'Nhập số lượng sau cắt cho ít nhất một màu - size.' [Locator expected to be visible] / bỏ trống Ca không báo required [Error: strict mode violation: GetByRole(AriaRole.Dialog, new() { NameRegex = new Regex("^Bàn\\ cắt") }).GetByL] |
| ST_M7_015 | System.InvalidOperationException : SAI: trống: không báo required / OK không disabled [Locator expected to be disabled] / thiếu toast 'Đã đóng lệnh cắt thiếu, lệnh cắt hoàn thành.' [Locator expected to be visible] / trạng thái không là 'Hoàn thành' sau F5 [Locator expected to be visible] |
| ST_M7_020 | System.InvalidOperationException : SAI: không hiện hộp 'Xác nhận số được giao?' [Locator expected to be visible] / từ chối thiếu lý do: OK không disabled [Locator expected to be disabled] |
| ST_M7_021 | System.InvalidOperationException : SAI: chưa tick: nút 'Xác nhận (0)' phải disabled [Locator expected to be disabled] |
| ST_M7_022 | System.InvalidOperationException : SAI: thiếu lý do: OK không disabled [Locator expected to be disabled] |

### Module 8 (9 case)

| Case | Thông báo lỗi |
|---|---|
| ST_M8_008 | System.InvalidOperationException : SAI: dòng đơn không phân công không báo 'Chưa có phân công nào cho dòng đơn này' [Locator expected to be visible] |
| ST_M8_013 | System.InvalidOperationException : SAI: số lượng 0 không báo 'Số lượng phải lớn hơn 0.' [Locator expected to be visible] / số lượng 0: nút Lưu không disabled [Locator expected to be disabled] |
| ST_M8_014 | System.InvalidOperationException : SAI: Nhập sai sản lượng không ghi chú: không báo bắt buộc + Lưu không disabled [Locator expected to be visible] / Lý do 'Khác' không ghi chú: không báo 'Lý do "Khác" bắt buộc ghi chú.' [Locator expected to be visible] |
| ST_M8_015 | System.InvalidOperationException : SAI: thiếu dòng 'Tối đa 50' [Locator expected to be visible] |
| ST_M8_016 | System.InvalidOperationException : SAI: sau hủy không hiện 'Phiếu đã hủy' [Locator expected to be visible] |
| ST_M8_017 | System.InvalidOperationException : SAI: thiếu lý do: không báo 'Quản đốc sửa phiếu phải nhập lý do.' / Lưu không disabled [Locator expected to be visible] / Ngày/Dòng đơn sửa được [Locator expected to be disabled] |
| ST_M8_019 | System.InvalidOperationException : SAI: thiếu toast 'Đã gửi đơn cắt bù cho Quản đốc duyệt.' [Locator expected to be visible] |
| ST_M8_020 | System.InvalidOperationException : SAI: không chọn chi tiết: không báo 'Chọn chi tiết cần cắt bù.' [Error: strict mode violation: GetByRole(AriaRole.Dialog).First.GetByText("Chọn chi tiết cần cắt bù.") resolved] |
| ST_M8_028 | System.InvalidOperationException : SAI: phiếu không chuyển 'Phiếu đã hủy' [Locator expected to be visible] |

### Module 9 (1 case)

| Case | Thông báo lỗi |
|---|---|
| ST_M9_002 | System.InvalidOperationException : SAI: 0 không báo 'Số hàng đạt phải lớn hơn 0.' [Locator expected to be visible] / 0: nút Lưu không disabled [Locator expected to be disabled] |

### Module 10 (2 case)

| Case | Thông báo lỗi |
|---|---|
| ST_M10_006 | System.InvalidOperationException : SAI: km 10.000.000 (MAX_ODOMETER+1) không bị chặn [Locator expected to be visible] |
| ST_M10_012 | System.InvalidOperationException : SAI: đếm lệch để trống lý do: thiếu 'Đếm lệch số sổ, vui lòng ghi lý do.' + Lưu disabled [Locator expected to be visible] / không có phản hồi khi >1.000 dòng (không nhập được 1.001 dòng trên giao diện: server không có đủ 1.001 mặt hàng ST_AUTO_) [Locator expected to be visible] |

### Module 11 (8 case)

| Case | Thông báo lỗi |
|---|---|
| ST_M11_002 | Microsoft.Playwright.PlaywrightException : Locator expected to be visible Call log: - - LocatorAssertions.ToBeVisibleAsync with timeout 10000ms - - waiting for GetByRole(AriaRole.Dialog).Filter(new() { HasText = "Thêm xe" }).Last.Locator(".ant-form-item-explain-error").First |
| ST_M11_003 | System.InvalidOperationException : SAI: 0,09 không bị báo lỗi / Lưu không disabled [Locator expected to be visible] / 9999,1 không bị báo lỗi / Lưu không disabled [Locator expected to be disabled] |
| ST_M11_006 | System.InvalidOperationException : SAI: thiếu toast 'Đã ghi chuyến, chờ kết thúc chuyến.' [Locator expected to be visible] / Admin không thấy xe 'Đang chạy' kèm tài xế [Locator expected to be visible] |
| ST_M11_008 | System.InvalidOperationException : SAI: Admin không thấy xe 'Rảnh' [Locator expected to be visible] |
| ST_M11_009 | System.InvalidOperationException : SAI: ảnh thứ 6 không bị chặn [Locator expected to have count '5'] |
| ST_M11_012 | Microsoft.Playwright.PlaywrightException : Locator expected to be visible Call log: - - LocatorAssertions.ToBeVisibleAsync with timeout 10000ms - - waiting for Locator(".ant-message-notice, .ant-notification-notice").Filter(new() { HasTextRegex = new Regex("Đã\\ ghi\\ chuyến,\\ chờ\\ kết\\ thúc\\ chuyến\\.", RegexOptions.IgnoreCase) }).First |
| ST_M11_013 | System.TimeoutException : Timeout 15000ms exceeded. Call log: - - waiting for GetByRole(AriaRole.Dialog).Filter(new() { HasText = "Ghi chuyến mới" }).Last.GetByLabel("Ngày") - - locator resolved to <input size="12" id="tripDate" autocomplete="off" value="17/12/2026" aria-invalid="false" aria-required="true" placeholder="dd/mm/yyyy"/> - - attempting click action - 2 × waiting for element to be visible, enabled and stable - - element is not stable - - retrying click action - - waiting 20ms - - waiting for element to be visible, enabled and stable - - element is not stable - - retrying click acti… |
| ST_M11_018 | System.InvalidOperationException : SAI: Admin không thấy xe 'Rảnh' không reload [Locator expected to be visible] |

### Module 12 (15 case)

| Case | Thông báo lỗi |
|---|---|
| ST_M12_002 | System.InvalidOperationException : SAI: đã nhập lượt quẹt mã 5678 nhưng không có danh sách mã chưa khớp / nút 'Gán mã chấm công' để gán [Locator expected to be visible] |
| ST_M12_003 | System.InvalidOperationException : SAI: không có nút 'Gán mã chấm công' trên giao diện (danh sách mã chưa khớp không được hiển thị) [Timeout 4000ms exceeded.] |
| ST_M12_004 | System.InvalidOperationException : SAI: công nhân không tạo được đơn 'Chấm công bù' trên giao diện (/requests không có loại này cho vai trò nào) [Locator expected to be visible] |
| ST_M12_007 | System.InvalidOperationException : SAI: file .csv không bị chặn [Locator expected to be visible] |
| ST_M12_009 | System.InvalidOperationException : SAI: không có tick ăn (Worker chưa quẹt vân tay hôm nay: không dựng được dữ liệu máy chấm công) [Locator expected to be visible] |
| ST_M12_011 | System.InvalidOperationException : SAI: không có ô 'Số suất khách' [Locator expected to be visible] / bỏ trống không báo 'Vui lòng nhập số suất khách.' [Timeout 15000ms exceeded.] / −1 không bị chặn [Timeout 15000ms exceeded.] / 0 không lưu được [Timeout 15000ms exceeded.] / ghi chú 301 không bị chặn [Timeout 15000ms exceeded.] / Đơn giá nhập được trước giờ chốt [Locator expected to be disabled] |
| ST_M12_013 | System.InvalidOperationException : SAI: không chọn được 'Người xử lý' WK [Timeout 15000ms exceeded.] / thiếu toast 'Đã gửi đơn, đang chờ xử lý.' [Locator expected to be visible] |
| ST_M12_014 | System.InvalidOperationException : SAI: Tiêu đề 201 không bị chặn [Expected value to be less than or equal to 200, but found 201 (difference of 1).] |
| ST_M12_015 | System.InvalidOperationException : SAI: người tạo không thấy 'Bị từ chối' [Locator expected to be visible] |
| ST_M12_016 | System.InvalidOperationException : SAI: id không tồn tại: không có thông báo rõ ràng [Locator expected to be visible] |
| ST_M12_017 | System.InvalidOperationException : SAI: thiếu toast 'Đã hoàn thành đơn.' [Locator expected to be visible] |
| ST_M12_023 | System.InvalidOperationException : SAI: tiêu đề/nút của modal không phải 'Tạo hồ sơ …' [Locator expected to be visible] |
| ST_M12_024 | System.InvalidOperationException : SAI: tiêu đề/nút của modal không phải 'Tạo hồ sơ …' [Locator expected to be visible] |
| ST_M12_026 | System.InvalidOperationException : SAI: số lượng vượt còn xin được không báo lỗi inline / nút gửi không disabled [Locator expected to be disabled] |
| ST_M12_027 | System.InvalidOperationException : SAI: màn người tạo không tự đổi trạng thái đơn không reload [Locator expected to be visible] / không dựng được 'TL xác nhận rà soát suất ăn' để kiểm cập nhật suất ăn của Accountant [Locator expected to be visible] |

### Module 13 (2 case)

| Case | Thông báo lỗi |
|---|---|
| ST_M13_010 | System.InvalidOperationException : SAI: thiếu thẻ 'Thành tiền' [Locator expected to be visible] / thiếu thẻ 'Phế phẩm' [Locator expected to be visible] |
| ST_M13_017 | Microsoft.Playwright.PlaywrightException : Locator expected to be visible Call log: - - LocatorAssertions.ToBeVisibleAsync with timeout 10000ms - - waiting for Locator(".ant-message-notice, .ant-notification-notice").Filter(new() { HasTextRegex = new Regex("Đã\\ ghi\\ nhận\\ lần\\ thanh\\ toán\\.", RegexOptions.IgnoreCase) }).First |

### Module 14 (7 case)

| Case | Thông báo lỗi |
|---|---|
| ST_M14_003 | System.InvalidOperationException : SAI: không có tháng nào hiện thẻ 'Tháng đã khóa' (không dựng được tháng đã khóa) [Locator expected to be visible] |
| ST_M14_011 | System.InvalidOperationException : SAI: Accountant: không thấy đơn đã giao trong bảng doanh thu [Timeout 15000ms exceeded.] / Admin: không thấy đơn đã giao trong bảng doanh thu [Timeout 15000ms exceeded.] / số liệu Accountant và Admin không khớp [Expected boolean to be True, but found False.] |
| ST_M14_012 | System.InvalidOperationException : SAI: tháng hiện tại không đủ 3 mục đầu vào để 'Tính ngay' (không dựng được chi phí tháng + lương duyệt) [Locator expected to be enabled] |
| ST_M14_014 | System.InvalidOperationException : SAI: không tải được Excel tổng hợp chi phí [Timeout 10000ms exceeded while waiting for event "Download"] / không có thẻ 'Tháng đã khóa' [Locator expected to be visible] |
| ST_M14_019 | System.InvalidOperationException : SAI: không có kết quả hòa vốn có mã thặng dư âm/dương/0 (không dựng được dữ liệu đầu vào) [Locator expected to be visible] |
| ST_M14_020 | System.InvalidOperationException : SAI: không có lịch sử các lần tính để mở lần tính cũ [Timeout 3000ms exceeded.] |
| ST_M14_022 | System.InvalidOperationException : SAI: doanh thu không tự cập nhật đơn vừa giao không reload [Locator expected to be visible] |

## Phần 3. NFR (Report-5.4)

Chưa chạy lại. Lần gần nhất NFR Group 3 (bảo mật) Round 1: 15/53 Failed (006, 008, 014, 015, 020, 024, 030, 031, 032, 033, 039, 041, 046, 047, 050). Chi tiết ở tests/docs/ST_RESULTS/NFR_G3_Round1_Failed.md.
