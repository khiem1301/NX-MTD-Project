# NX-MTD Entity Descriptions

## Module 1: Identity, Organization, Grading & System

**Entity: User**

| Field | Value |
| :--- | :--- |
| Purpose | A person employed by the factory, together with their single login account and role. |
| Key business attributes | Employee code, full name, gender (Male / Female), date of birth, phone, avatar URL, role (Admin / Manager / Accountant / Warehouse Keeper / Team Leader / Team Deputy / QA/QC / Electrician / Worker), pay type (Piece Rate / Daily / Monthly), attendance code, start date, resign date, status (Active / Resigned), username, password hash, is temporary password, account status (Active / Locked), locked at, lock reason |
| Business identity | Unique employee code; unique username; attendance code is unique when assigned. |
| Status / lifecycle | Employment: Active (working) · Resigned (left, resign date recorded). Account: Active (can sign in) · Locked (blocked by Admin with a reason). |

**Entity: Team**

| Field | Value |
| :--- | :--- |
| Purpose | An organizational group of employees working in cutting, sewing or the office. |
| Key business attributes | Team code, team type (Cutting / Sewing / Office), status (Active / Discontinued) |
| Business identity | Unique team code. |
| Status / lifecycle | Active (in operation) · Discontinued (no longer used) |

**Entity: Grade Level Code**

| Field | Value |
| :--- | :--- |
| Purpose | A worker skill grade, such as A, B, C or D, that can be assigned to employees. |
| Key business attributes | Grade code, status (Active / Inactive) |
| Business identity | Unique grade code. |
| Status / lifecycle | Active (available for use) · Inactive (disabled by Admin) |

**Entity: Grade Level**

| Field | Value |
| :--- | :--- |
| Purpose | The monthly amount paid for a grade from a given effective date. |
| Key business attributes | Monthly amount, effective date |
| Business identity | One record per grade code and effective date. |
| Status / lifecycle | N/A (reference master data — created and maintained by Admin) |

**Entity: Grade Evaluation**

| Field | Value |
| :--- | :--- |
| Purpose | A proposal to change a worker’s skill grade and the decision made on it; applied proposals form the grade history. |
| Key business attributes | Reason, recent defect count, evaluation date, status (Submitted / Applied / Not Applied), effective date, considered at, decision note |
| Business identity | One record per worker, proposer and evaluation date. |
| Status / lifecycle | Submitted (awaiting decision) · Applied (new grade takes effect) · Not Applied (proposal declined) |

**Entity: Announcement**

| Field | Value |
| :--- | :--- |
| Purpose | A quick message sent by a Manager or Admin to the whole factory, to teams or to roles. |
| Key business attributes | Content, priority (Normal / Urgent), target scope (All / Team / Role), sent at |
| Business identity | No unique business key; identified by sender, sent time and content. |
| Status / lifecycle | N/A (no status — a message is recorded when it is sent) |

**Entity: Announcement Target**

| Field | Value |
| :--- | :--- |
| Purpose | One team or one role that an announcement is addressed to. |
| Key business attributes | Target role (Admin / Manager / Accountant / Warehouse Keeper / Team Leader / Team Deputy / QA/QC / Electrician / Worker) |
| Business identity | One entry per announcement and targeted team or role (not enforced as a unique key). |
| Status / lifecycle | N/A (follows its announcement) |

**Entity: Notification**

| Field | Value |
| :--- | :--- |
| Purpose | A message delivered to one user about an announcement, request, warehouse, production or system event. |
| Key business attributes | Source type (Announcement / Request / Warehouse / Production / System), ref table, title, message, link URL, read at, is read, push status (Pending / Sent / Failed / Skipped) |
| Business identity | No unique business key; identified by recipient, source record and time. |
| Status / lifecycle | Delivery: Pending (queued) · Sent (pushed) · Failed (push error) · Skipped (not pushed). Reading: Unread · Read. Records are kept for 90 days. |

**Entity: Audit Log**

| Field | Value |
| :--- | :--- |
| Purpose | A history entry recording who or what changed a business record and how. |
| Key business attributes | Table name, action (Insert / Update / Delete / Approve / Reject / Confirm / Lock / Unlock / Login), old values, new values, reason, summary, changed at |
| Business identity | No unique business key; identified by table name, affected record, action and change time. |
| Status / lifecycle | N/A (append-only history — entries have no status) |

**Entity: System Setting**

| Field | Value |
| :--- | :--- |
| Purpose | A configurable system parameter, such as the working-day end time or an order input limit. |
| Key business attributes | Setting key, setting value, description |
| Business identity | Unique setting key. |
| Status / lifecycle | N/A (reference master data — created and maintained by Admin) |

## Module 2: Attendance & Meals

**Entity: Attendance Sync Session**

| Field | Value |
| :--- | :--- |
| Purpose | One run that loads attendance punches from Ronald Jack Pro or from an Excel file. |
| Key business attributes | Source (RJ Sync / Excel Import), started at, finished at, records received, records inserted, status (Running / Succeeded / Failed), error message, file name |
| Business identity | No unique business key; identified by source and start time. |
| Status / lifecycle | Running (in progress) · Succeeded (completed) · Failed (stopped with an error message) |

**Entity: Attendance Log**

| Field | Value |
| :--- | :--- |
| Purpose | A single fingerprint punch captured by the attendance machine. |
| Key business attributes | Attendance code, punch time, work date |
| Business identity | One record per attendance code and punch time. |
| Status / lifecycle | N/A (raw device data — no status) |

**Entity: RJ Employee Snapshot**

| Field | Value |
| :--- | :--- |
| Purpose | A cached copy of an employee entry held in Ronald Jack Pro, used to map attendance codes. |
| Key business attributes | Attendance code, full name, RJ employee code, synced at |
| Business identity | Unique attendance code. |
| Status / lifecycle | N/A (cache rewritten by each synchronization cycle) |

**Entity: Attendance Adjustment**

| Field | Value |
| :--- | :--- |
| Purpose | A manual attendance entry or correction recorded for an employee on one work date. |
| Key business attributes | Work date, adjustment type (Forgot Punch / Fingerprint Fail / Offsite Work / Approved Request), reason, check in, check out, recorded at |
| Business identity | One record per employee and work date. |
| Status / lifecycle | N/A (no status — takes effect when recorded) |

**Entity: Daily Timesheet**

| Field | Value |
| :--- | :--- |
| Purpose | The calculated attendance result of an employee for one work date. |
| Key business attributes | Work date, check in, check out, worked hours, workday value, overtime hours, is missing punch, has extra punch, is Sunday, source (Fingerprint / Adjustment), note |
| Business identity | One record per employee and work date. |
| Status / lifecycle | N/A (no status — recalculated from punches and adjustments) |

**Entity: Daily Meal**

| Field | Value |
| :--- | :--- |
| Purpose | The factory meal headcount for one date, including office staff and guests. |
| Key business attributes | Meal date, status (Open / Auto Closed / Closed / Kitchen Notified), office count, guest count, guest note, meal price, attendance incomplete, auto closed at, closed at, kitchen notified at |
| Business identity | Unique meal date. |
| Status / lifecycle | Open (registration allowed) · Auto Closed (closed by the scheduled job) · Closed (closed for changes) · Kitchen Notified (headcount sent to the kitchen) |

**Entity: Team Meal Confirmation**

| Field | Value |
| :--- | :--- |
| Purpose | The meal count of one team for a given day. |
| Key business attributes | Meal count, attendance count, source (Confirmed / Attendance), confirmed at, reminded at |
| Business identity | One record per daily meal and team. |
| Status / lifecycle | Confirmed (count confirmed by the team leader) · Attendance (count taken from attendance by the system) |

**Entity: Meal Registration**

| Field | Value |
| :--- | :--- |
| Purpose | Whether one employee will eat the factory meal on a given day. |
| Key business attributes | Will eat |
| Business identity | One record per daily meal and employee. |
| Status / lifecycle | N/A (no status — editable until the meal is closed) |

## Module 3: Product Engineering

**Entity: Product**

| Field | Value |
| :--- | :--- |
| Purpose | A garment style that the factory sews for customers. |
| Key business attributes | Product code, sample image URL, description, status (Active / Discontinued) |
| Business identity | Unique product code. |
| Status / lifecycle | Active (in use) · Discontinued (retired) |

**Entity: Product Color**

| Field | Value |
| :--- | :--- |
| Purpose | A colorway offered for a product. |
| Key business attributes | Color |
| Business identity | One record per product and color name. |
| Status / lifecycle | N/A (reference master data — maintained as part of its product) |

**Entity: Product Variant**

| Field | Value |
| :--- | :--- |
| Purpose | A sellable combination of product color and size. |
| Key business attributes | Size code (XS / S / M / L / XL / XXL / 3XL / Free), status (Active / Discontinued) |
| Business identity | One record per product color and size code. |
| Status / lifecycle | Active (can be ordered) · Discontinued (no longer offered) |

**Entity: Product Image**

| Field | Value |
| :--- | :--- |
| Purpose | An additional picture of a product, with at most five per product. |
| Key business attributes | Image key, sort order |
| Business identity | One record per product and sort order. |
| Status / lifecycle | N/A (reference master data — maintained as part of its product) |

**Entity: Product Component**

| Field | Value |
| :--- | :--- |
| Purpose | A part of a garment, either a fabric panel to be cut or a trim to be attached. |
| Key business attributes | Component name, component type (Panel / Trim), pieces per garment, status (Active / Discontinued) |
| Business identity | One record per product and component name. |
| Status / lifecycle | Active (in use) · Discontinued (retired) |

**Entity: Product Component Material**

| Field | Value |
| :--- | :--- |
| Purpose | The material standard stating which material a component uses for a given product color. |
| Key business attributes | Spec note, status (Active / Discontinued) |
| Business identity | One record per product color, component and material. |
| Status / lifecycle | Active (in use) · Discontinued (hidden because documents already reference it) |

**Entity: Operation Group**

| Field | Value |
| :--- | :--- |
| Purpose | A named group of related sewing or cutting operations of a product. |
| Key business attributes | Group name |
| Business identity | One record per product and group name. |
| Status / lifecycle | N/A (reference master data — maintained as part of its product) |

**Entity: Operation**

| Field | Value |
| :--- | :--- |
| Purpose | A single work step required to make a product. |
| Key business attributes | Operation code, operation name, station sequence, skill level, standard time sec, team type (Cutting / Sewing), is final step, status (Active / Discontinued) |
| Business identity | One record per product and operation code; at most one active final step per product. |
| Status / lifecycle | Active (in use) · Discontinued (retired) |

**Entity: Piece Rate**

| Field | Value |
| :--- | :--- |
| Purpose | The amount paid per piece for an operation from a given effective date. |
| Key business attributes | Rate, effective date, status (Draft / Pending Approval / Approved / Rejected), submitted at, approved at, decision note |
| Business identity | One record per operation and effective date. |
| Status / lifecycle | Draft (being prepared) · Pending Approval (submitted to Admin) · Approved (usable for output) · Rejected (declined with a note) |

## Module 4: Sales Order & Delivery

**Entity: Customer**

| Field | Value |
| :--- | :--- |
| Purpose | A company that places sewing orders with the factory. |
| Key business attributes | Customer name, phone, email, default address, status (Active / Discontinued), discontinue reason |
| Business identity | Unique customer name; phone and email are unique when provided. |
| Status / lifecycle | Active (can place orders) · Discontinued (stopped, with a reason) |

**Entity: Customer Order**

| Field | Value |
| :--- | :--- |
| Purpose | A contract sewing order received from a customer. |
| Key business attributes | Order code, received date, due date, material status (Awaiting / Partial / Complete), status (New / In Production / In Delivery / Partially Delivered / Delivered / Completed / Cancelled / Stopped), delay risk since, is delay risk, stop reason, note, customer delivery count, customer delivery date, customer delivery date to, final amount, final amount reason, delivery address, final amount set at, material budget percent, labor budget percent |
| Business identity | Unique order code. |
| Status / lifecycle | Order: New (received) · In Production · In Delivery · Partially Delivered · Delivered (full quantity shipped) · Completed (closed) · Cancelled · Stopped (halted with a reason). Material: Awaiting (none yet) · Partial (some available) · Complete (all available). |

**Entity: Order Line**

| Field | Value |
| :--- | :--- |
| Purpose | The ordered quantity and CMT price of one product variant within a customer order. |
| Key business attributes | Ordered qty, CMT unit price |
| Business identity | One record per customer order and product variant. |
| Status / lifecycle | N/A (line item — follows its customer order) |

**Entity: Order Material**

| Field | Value |
| :--- | :--- |
| Purpose | The quantity of one material that an order needs, split between customer supply and factory purchase. |
| Key business attributes | Required qty, customer qty, purchase qty, source (Supplier / Customer / Both), note |
| Business identity | One record per customer order and material. |
| Status / lifecycle | N/A (line item — follows its customer order) |

**Entity: Delivery Schedule Date**

| Field | Value |
| :--- | :--- |
| Purpose | One planned delivery date of materials for an order, purchase order or shortage request. |
| Key business attributes | Seq no, delivery date |
| Business identity | One record per purchase order, customer order or request and sequence number. |
| Status / lifecycle | N/A (schedule entry — follows its parent document) |

**Entity: Dispatch Note**

| Field | Value |
| :--- | :--- |
| Purpose | A document that releases finished goods from the warehouse for delivery to the customer. |
| Key business attributes | Dispatch code, delivery date, delivery address, note, status (Pending / Rejected / Cancelled / In Delivery / Delivered), reject reason, dispatched at, customer received date, delivery method (Customer Pickup / Company Vehicle) |
| Business identity | Unique dispatch code. |
| Status / lifecycle | Pending (awaiting dispatch) · Rejected (refused with a reason) · Cancelled · In Delivery (goods have left) · Delivered (customer received) |

**Entity: Dispatch Note Line**

| Field | Value |
| :--- | :--- |
| Purpose | The quantity of one order line shipped on a dispatch note. |
| Key business attributes | Issue qty |
| Business identity | One record per dispatch note and order line. |
| Status / lifecycle | N/A (line item — follows its dispatch note) |

**Entity: Vehicle**

| Field | Value |
| :--- | :--- |
| Purpose | A company vehicle used for transport. |
| Key business attributes | Plate number, vehicle type, fuel norm per100 km, status (Active / Discontinued) |
| Business identity | Unique plate number. |
| Status / lifecycle | Active (available) · Discontinued (out of use) |

**Entity: Vehicle Trip**

| Field | Value |
| :--- | :--- |
| Purpose | One journey of a company vehicle, with distance and fuel records. |
| Key business attributes | Trip date, driver name, purpose, odometer start, odometer end, fuel liters, fuel cost, status (Started / Completed), km gap warning, fuel over norm warning, recorded at |
| Business identity | One record per vehicle, trip date and starting odometer; a vehicle has at most one open trip. |
| Status / lifecycle | Started (vehicle is out) · Completed (ending odometer recorded) |

## Module 5: Purchasing, Receiving & Requests

**Entity: Supplier**

| Field | Value |
| :--- | :--- |
| Purpose | A vendor from whom the factory buys materials. |
| Key business attributes | Supplier name, phone, email, address, material types, note, status (Active / Discontinued), discontinue reason |
| Business identity | Unique supplier name; phone and email are unique when provided. |
| Status / lifecycle | Active (can receive purchase orders) · Discontinued (stopped, with a reason) |

**Entity: Purchase Order**

| Field | Value |
| :--- | :--- |
| Purpose | An order to buy materials, tracking both goods receipt and payment. |
| Key business attributes | PO code, order date, expected delivery count, goods status (Pending Finalisation / Ordered / Partially Received / Received / Closed Short / Customer Supplied / Rejected), payment status (Unpaid / Partially Paid / Paid / Returned), reject reason, payment return reason, payment date, paid amount, payment method (Bank Transfer / Cash), payment note, note, expected delivery date, expected delivery date to, actual amount, actual amount set at |
| Business identity | Unique PO code. |
| Status / lifecycle | Goods: Pending Finalisation (supplier and price not yet fixed) · Ordered · Partially Received · Received · Closed Short (remainder will not be replenished) · Customer Supplied · Rejected. Payment: Unpaid · Partially Paid · Paid · Returned (sent back with a reason). |

**Entity: Purchase Order Line**

| Field | Value |
| :--- | :--- |
| Purpose | One material, with quantity and unit price, on a purchase order. |
| Key business attributes | Ordered qty, not replenished qty, unit price, amount |
| Business identity | One record per purchase order and order material, or per purchase order and material for general purchases. |
| Status / lifecycle | N/A (line item — follows its purchase order) |

**Entity: Material Receipt**

| Field | Value |
| :--- | :--- |
| Purpose | A document recording materials received into the warehouse from a supplier or customer. |
| Key business attributes | Receipt code, source (Supplier / Customer), receipt date, status (Pending / Confirmed / Returned), return reason, note, submitted at, confirmed at |
| Business identity | Unique receipt code. |
| Status / lifecycle | Pending (awaiting Manager confirmation) · Confirmed (stock increased) · Returned (sent back with a reason) |

**Entity: Material Receipt Line**

| Field | Value |
| :--- | :--- |
| Purpose | The accepted quantity of one material on a material receipt. |
| Key business attributes | Accepted qty |
| Business identity | One record per material receipt and order material, or per receipt and material when there is no order material. |
| Status / lifecycle | N/A (line item — follows its material receipt) |

**Entity: Request**

| Field | Value |
| :--- | :--- |
| Purpose | An internal request or system-generated task that a responsible role or team must handle. |
| Key business attributes | Request code, request type code (Spare Parts / New Machine / Machine Supplies / Machine Repair / Attendance Correction / Material Supplement / Defective Material / Replacement Cutting / Short Delivery / Material Requisition / Semi-Finished Requisition / Material Purchase / Other), status (Pending Approval / Pending Processing / Approved / Rejected / Completed / Cancelled / Not Completed), target date, title, content, decided at, decision note, result note, completed at, shortage resolution (Replenish / No Replenish), expected delivery count, target date to, handler role code (Admin / Manager / Accountant / Warehouse Keeper / Team Leader) |
| Business identity | Unique request code. |
| Status / lifecycle | Pending Approval · Pending Processing (system task awaiting action) · Approved · Rejected · Completed · Cancelled · Not Completed (could not be fulfilled, with a result note) |

**Entity: Request Line**

| Field | Value |
| :--- | :--- |
| Purpose | One item and quantity asked for or reported within a request. |
| Key business attributes | Item description, quantity, replenish qty |
| Business identity | No unique business key; identified by its request and the item it refers to. |
| Status / lifecycle | N/A (line item — follows its request) |

**Entity: Attachment**

| Field | Value |
| :--- | :--- |
| Purpose | A file or photo attached to a business document. |
| Key business attributes | Owner type (Request / Purchase Order / Material Receipt / Material Return / Defect Record / Dispatch Note / Vehicle Trip / Payroll / Accounting Period / Attendance Import), purpose (Photo / Document Photo / Payment Proof / Signed Issue Slip / Signed Delivery Note / Fuel Receipt / Import File), file URL, file name, content type, is current, removed at, uploaded at |
| Business identity | No unique business key; identified by owner document, purpose and file. |
| Status / lifecycle | Current (in use) · Removed (replaced or deleted; the file is purged after 15 days) |

## Module 6: Warehouse & Inventory

**Entity: Material**

| Field | Value |
| :--- | :--- |
| Purpose | A fabric, trim or scrap item that the warehouse stores and issues. |
| Key business attributes | Material name, color, unit, status (Active / Discontinued), width m, material type (Fabric / Trim / Scrap), material code |
| Business identity | Unique material code; the combination of name, type and color is also unique. |
| Status / lifecycle | Active (in use) · Discontinued (retired) |

**Entity: Stock Balance**

| Field | Value |
| :--- | :--- |
| Purpose | The current on-hand quantity of one item in one warehouse. |
| Key business attributes | Warehouse type (Material / Semi-Finished / Finished), on hand qty |
| Business identity | One record per warehouse type and item (material, or order line with optional component material). |
| Status / lifecycle | N/A (no status — updated by stock transactions) |

**Entity: Stock Transaction**

| Field | Value |
| :--- | :--- |
| Purpose | A stock card entry recording one quantity movement and the resulting balance. |
| Key business attributes | Source doc type (Material Receipt / Material Issue / Material Return / Cut Handover / FG Handover / Dispatch Note / Stocktake), qty change, balance after, transaction date |
| Business identity | One record per source document, source line and stock balance. |
| Status / lifecycle | N/A (append-only ledger — no status) |

**Entity: Stocktake**

| Field | Value |
| :--- | :--- |
| Purpose | A physical inventory count of a warehouse. |
| Key business attributes | Stocktake code, warehouse type (Material / Semi-Finished / Finished), scope, stocktake date, status (Pending Approval / Approved / Returned), return reason, approved at |
| Business identity | Unique stocktake code. |
| Status / lifecycle | Pending Approval (counted, awaiting review) · Approved (differences accepted) · Returned (sent back with a reason) |

**Entity: Stocktake Line**

| Field | Value |
| :--- | :--- |
| Purpose | The book and counted quantities of one stock balance within a stocktake. |
| Key business attributes | Book qty, counted qty, difference qty, note |
| Business identity | One record per stocktake and stock balance. |
| Status / lifecycle | N/A (line item — follows its stocktake) |

**Entity: Material Issue**

| Field | Value |
| :--- | :--- |
| Purpose | A document issuing materials or semi-finished goods from the warehouse to a team. |
| Key business attributes | Issue code, warehouse type (Material / Semi-Finished), issue date, status (Pending Receipt / Received / Rejected), received at, reject reason |
| Business identity | Unique issue code. |
| Status / lifecycle | Pending Receipt (awaiting the receiving team) · Received (confirmed by the team) · Rejected (refused with a reason) |

**Entity: Material Issue Line**

| Field | Value |
| :--- | :--- |
| Purpose | The issued and confirmed quantity of one item on a material issue. |
| Key business attributes | Issued qty, confirmed qty, discrepancy reason |
| Business identity | One record per material issue and item (material, order line and component material). |
| Status / lifecycle | N/A (line item — follows its material issue) |

**Entity: Material Return**

| Field | Value |
| :--- | :--- |
| Purpose | A document returning leftover materials, semi-finished goods or scrap from a team to the warehouse. |
| Key business attributes | Return code, note, status (Pending / Confirmed / Rejected / Cancelled), confirmed at, reject reason, warehouse type (Material / Semi-Finished) |
| Business identity | Unique return code. |
| Status / lifecycle | Pending (awaiting warehouse confirmation) · Confirmed (accepted into stock) · Rejected (refused with a reason) · Cancelled (withdrawn) |

**Entity: Material Return Line**

| Field | Value |
| :--- | :--- |
| Purpose | The returned and confirmed quantity of one item on a material return. |
| Key business attributes | Returned qty, confirmed qty, discrepancy reason |
| Business identity | One record per material return and material or order line. |
| Status / lifecycle | N/A (line item — follows its material return) |

## Module 7: Cutting & Markers

**Entity: Work Order**

| Field | Value |
| :--- | :--- |
| Purpose | A cutting instruction for one product of a customer order, assigned to a cutting team. |
| Key business attributes | Work order code, due date, status (Open / Cutting / Completed / Cancelled), note, completed at, fabric tolerance percent |
| Business identity | Unique work order code. |
| Status / lifecycle | Open (issued) · Cutting (in progress) · Completed · Cancelled |

**Entity: Work Order Line**

| Field | Value |
| :--- | :--- |
| Purpose | The planned cut quantity of one order line within a work order. |
| Key business attributes | Planned qty |
| Business identity | One record per work order, order line and component material. |
| Status / lifecycle | N/A (line item — follows its work order) |

**Entity: Cutting Lay**

| Field | Value |
| :--- | :--- |
| Purpose | One fabric spreading and cutting session performed for a work order. |
| Key business attributes | Work date, shift code (Morning / Afternoon / Overtime), lay sequence, note, status (Recorded / Locked) |
| Business identity | One record per cutting team, work date, shift and lay sequence. |
| Status / lifecycle | Recorded (editable) · Locked (closed to changes) |

**Entity: Cutting Lay Line**

| Field | Value |
| :--- | :--- |
| Purpose | The actual quantity cut for one order line in a cutting lay. |
| Key business attributes | Actual qty |
| Business identity | One record per cutting lay, order line and component material. |
| Status / lifecycle | N/A (line item — follows its cutting lay) |

**Entity: Cutting Lay Fabric**

| Field | Value |
| :--- | :--- |
| Purpose | The length of one fabric consumed by a cutting lay. |
| Key business attributes | Used m |
| Business identity | One record per cutting lay and material. |
| Status / lifecycle | N/A (line item — follows its cutting lay) |

**Entity: Cut Handover**

| Field | Value |
| :--- | :--- |
| Purpose | A transfer of cut semi-finished goods from the cutting team to the warehouse. |
| Key business attributes | Handover code, handed at, status (Pending / Confirmed / Rejected / Cancelled), confirmed at, reject reason |
| Business identity | Unique handover code. |
| Status / lifecycle | Pending (awaiting warehouse confirmation) · Confirmed (accepted into stock) · Rejected (refused with a reason) · Cancelled (withdrawn) |

**Entity: Cut Handover Line**

| Field | Value |
| :--- | :--- |
| Purpose | The handed and confirmed quantity of one order line in a cut handover. |
| Key business attributes | Handed qty, confirmed qty, discrepancy reason |
| Business identity | One record per cut handover, order line and component material. |
| Status / lifecycle | N/A (line item — follows its cut handover) |

**Entity: Product Marker**

| Field | Value |
| :--- | :--- |
| Purpose | A cutting marker prepared for an order and product, used to estimate fabric length. |
| Key business attributes | Marker no, marker code, length m, status (Active / Discontinued), width m |
| Business identity | One record per order, product, marker number and marker code. |
| Status / lifecycle | Active (used for estimation) · Discontinued (no longer used) |

**Entity: Product Marker Ratio**

| Field | Value |
| :--- | :--- |
| Purpose | The number of garments of one size obtained per ply of a marker. |
| Key business attributes | Size code, pieces per ply |
| Business identity | One record per product marker and size code. |
| Status / lifecycle | N/A (reference data — maintained as part of its marker) |

**Entity: Product Marker Component**

| Field | Value |
| :--- | :--- |
| Purpose | The assignment of a product component to a marker group. |
| Key business attributes | Marker no |
| Business identity | One record per product, marker number and component. |
| Status / lifecycle | N/A (reference master data — maintained as part of its product) |

**Entity: Product Marker Fabric**

| Field | Value |
| :--- | :--- |
| Purpose | The fabric on which a marker group is spread for a given product color. |
| Key business attributes | Marker no |
| Business identity | One record per product, marker number and product color. |
| Status / lifecycle | N/A (reference master data — maintained as part of its product) |

## Module 8: Sewing, KPI & Quality Control

**Entity: KPI Target**

| Field | Value |
| :--- | :--- |
| Purpose | A finished-quantity goal set for a sewing team on one product of an order over a period. |
| Key business attributes | Start date, end date, target finished qty, working days, status (Active / Closed / Cancelled), result (Achieved / Not Achieved) |
| Business identity | One non-cancelled record per order, product, sewing team and start date. |
| Status / lifecycle | Active (running) · Closed (period ended and evaluated) · Cancelled |

**Entity: KPI Target Line**

| Field | Value |
| :--- | :--- |
| Purpose | The part of a KPI target assigned to one order line. |
| Key business attributes | Target qty |
| Business identity | One record per KPI target and order line. |
| Status / lifecycle | N/A (line item — follows its KPI target) |

**Entity: KPI Daily Target**

| Field | Value |
| :--- | :--- |
| Purpose | The quantity a team is expected to finish on one working day of a KPI target. |
| Key business attributes | Work date, target qty |
| Business identity | One record per KPI target and work date. |
| Status / lifecycle | N/A (schedule entry — follows its KPI target) |

**Entity: Operation Assignment**

| Field | Value |
| :--- | :--- |
| Purpose | The assignment of a worker to an operation of an order within a sewing team. |
| Key business attributes | Valid from, valid to, assigned at |
| Business identity | At most one open assignment per sewing team, order, operation and worker. |
| Status / lifecycle | Active (no end date) · Ended (valid-to date set) |

**Entity: Work Allocation**

| Field | Value |
| :--- | :--- |
| Purpose | A quantity of work handed to, or retrieved from, a worker. |
| Key business attributes | Movement type (Handover / Retrieval), quantity, confirmed qty, discrepancy reason, retrieval reason (Operation Changed / Worker Absent / Style Finished / End Of Day / Adjusted), confirm mode (Worker / On Behalf / Leader / System), on behalf reason, status (Pending / Confirmed / Rejected), reject reason, confirmed at, work date, retrieval note |
| Business identity | No unique business key; identified by worker, order line, operation, work date and creation time. |
| Status / lifecycle | Pending (awaiting confirmation) · Confirmed · Rejected (refused with a reason) |

**Entity: Output Record**

| Field | Value |
| :--- | :--- |
| Purpose | The quantity a worker completed on an operation during a shift. |
| Key business attributes | Work date, shift code (Morning / Afternoon / Overtime), quantity, is outside assignment, no attendance warning, edit deadline, status (Saved / Locked), entered at |
| Business identity | One record per work date, shift, sewing team, order line, operation and worker. |
| Status / lifecycle | Saved (editable) · Locked (closed to changes) |

**Entity: Defect Record**

| Field | Value |
| :--- | :--- |
| Purpose | A report of defective, mis-recorded or lost pieces and the person held responsible. |
| Key business attributes | Defect code, work date, shift code (Morning / Afternoon / Overtime), defect type (Rework / Scrap / Output Error / QC Loss), quantity, defect reason code (Skipped Stitch / Crooked Seam / Wrong Size / Torn / Stained / Other), reason note, worker notified at, worker objection, objected at, edit deadline, status (Recorded / Confirmed / Cancelled / Locked), recorded at |
| Business identity | Unique defect code. |
| Status / lifecycle | Recorded (entered) · Confirmed (upheld by the Manager after an objection) · Cancelled · Locked (closed to changes) |

**Entity: QC Batch**

| Field | Value |
| :--- | :--- |
| Purpose | A final inspection count of finished garments that passed quality control. |
| Key business attributes | Work date, shift code (Morning / Afternoon / Overtime), batch time, finished qty, edit deadline |
| Business identity | One record per work date, shift, batch time, sewing team and order line. |
| Status / lifecycle | N/A (no status — editable until the edit deadline) |

**Entity: FG Handover**

| Field | Value |
| :--- | :--- |
| Purpose | A transfer of inspected finished goods from QA/QC to the finished-goods warehouse. |
| Key business attributes | Handover code, handed at, status (Pending / Confirmed / Rejected / Cancelled), confirmed at, reject reason |
| Business identity | Unique handover code. |
| Status / lifecycle | Pending (awaiting warehouse confirmation) · Confirmed (accepted into stock) · Rejected (refused with a reason) · Cancelled (withdrawn) |

**Entity: FG Handover Line**

| Field | Value |
| :--- | :--- |
| Purpose | The handed and confirmed quantity of one order line in a finished-goods handover. |
| Key business attributes | Handed qty, confirmed qty, discrepancy reason |
| Business identity | One record per FG handover and order line. |
| Status / lifecycle | N/A (line item — follows its FG handover) |

## Module 9: Finance & Payroll

**Entity: Accounting Period**

| Field | Value |
| :--- | :--- |
| Purpose | A calendar month used to collect costs, payroll and break-even results. |
| Key business attributes | Period month, start date, end date, status (Open / Locked), locked at |
| Business identity | One record per period month. |
| Status / lifecycle | Open (accepting entries) · Locked (closed; can be unlocked) |

**Entity: Monthly Cost**

| Field | Value |
| :--- | :--- |
| Purpose | A cost amount of one category incurred in an accounting period, optionally for a product. |
| Key business attributes | Cost category code (Meals / Fuel / Utilities / Premises / Machine Repair / Machine Supplies / Stationery / Materials Bought / Scrap / Other), cost type (Fixed / Variable), amount, quantity, note, imported at |
| Business identity | One record per accounting period, cost category and product. |
| Status / lifecycle | N/A (no status — governed by the accounting period) |

**Entity: Break Even Result**

| Field | Value |
| :--- | :--- |
| Purpose | A calculated break-even outcome of a product for an accounting period. |
| Key business attributes | Allocation basis (Labour Hours / Output), finished qty, CMT unit price, revenue, variable cost, allocated fixed cost, break even qty, percent reached, surplus value, is at risk, calculated at |
| Business identity | One record per accounting period, product, allocation basis and calculation time. |
| Status / lifecycle | N/A (calculation snapshot — no status) |

**Entity: Payroll**

| Field | Value |
| :--- | :--- |
| Purpose | The monthly payroll sheet submitted for approval. |
| Key business attributes | Status (Draft / Pending Approval / Approved / Rejected), submitted at, approved at, reject reason |
| Business identity | One payroll per accounting period. |
| Status / lifecycle | Draft (being prepared) · Pending Approval (submitted to Admin) · Approved · Rejected (returned with a reason) |

**Entity: Payslip**

| Field | Value |
| :--- | :--- |
| Purpose | The pay statement of one employee within a payroll. |
| Key business attributes | Work days, total additions, total deductions, insurance, net pay |
| Business identity | One record per payroll and employee. |
| Status / lifecycle | N/A (no status — follows its payroll) |

**Entity: Payslip Item**

| Field | Value |
| :--- | :--- |
| Purpose | A single addition, deduction, insurance or information line on a payslip. |
| Key business attributes | Item group (Addition / Deduction / Insurance / Info), item name, amount, sort order |
| Business identity | No unique business key; identified by payslip, item group and item name. |
| Status / lifecycle | N/A (line item — follows its payslip) |

**Entity: Order Payment**

| Field | Value |
| :--- | :--- |
| Purpose | A payment received from a customer for an order, or a negative amount paid back as compensation. |
| Key business attributes | Payment date, amount, payment method (Bank Transfer / Cash), payment note, edit reason |
| Business identity | No unique business key; identified by customer order, payment date and amount. |
| Status / lifecycle | N/A (no status — cannot be deleted; editable within 24 hours with a reason) |

**Entity: Purchase Payment**

| Field | Value |
| :--- | :--- |
| Purpose | One payment made to a supplier against a purchase order. |
| Key business attributes | Payment date, amount, payment method (Bank Transfer / Cash), payment note, edit reason |
| Business identity | No unique business key; identified by purchase order, payment date and amount. |
| Status / lifecycle | N/A (no status — cannot be deleted; editable within 24 hours with a reason) |
