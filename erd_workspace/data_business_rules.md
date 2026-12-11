# 3.3 Data Business Rules

## Module 1: Identity, Organization, Grading & System

| Rule | Description | Enforced On |
| :--- | :--- | :--- |
| Unique employee code | No two users may share the same employee code, regardless of role or employment status. | Employee creation and import from the attendance machine |
| Employee code format | An employee code is at most 20 characters and contains only unaccented letters, digits, dot, underscore and hyphen. | Employee creation |
| Unique username | No two users may share the same username. The system generates it from the full name and adds a numeric suffix when it is already taken. | Account creation |
| Unique email | An email address, when provided, must be valid and must not already belong to another user. | Office employee creation |
| Full name format | A full name is required, at most 100 characters, and contains only letters and single spaces between words. | Employee creation and update |
| Phone number format | A phone number, when provided, has 10 digits starting with 0, or `+84` followed by 9 digits. | Employee creation and update, own profile update |
| Birth date in the past | Date of birth, when provided, must be earlier than today. | Employee creation, own profile update |
| Gender values | Gender, when provided, is Male or Female. | Employee creation and update |
| Unique attendance code | An attendance code is between 1 and 99,999,999 and belongs to at most one user. | Employee creation, update, import and attendance code mapping |
| Web creation limited to office roles | Only Admin, Manager, Accountant, Warehouse Keeper, QA/QC and Electrician accounts can be created manually. Worker, Team Leader and Team Deputy must originate from the attendance machine. | Employee creation and role change |
| Privileged role assignment | Only an Admin may assign or change the Admin, Manager and Accountant roles. A Manager cannot view or manage Admin and Accountant users. | Employee creation, update, resignation, account lock, unlock and password reset |
| No self-administration | A user cannot lock, reset the password of, or record the resignation of their own account. | Account lock, password reset, resignation |
| Role and team compatibility | A Team Leader or Team Deputy must belong to a Cutting or Sewing team. A Worker cannot belong to an Office team, and an Accountant cannot belong to a Sewing team. | Employee creation, update and import (leader and deputy placement also at appointment and on any direct save) |
| One leader and one deputy per team | A team has at most one active Team Leader and one active Team Deputy. Appointing a new one returns the previous holder to the Worker role. | Employee save and team appointment |
| Appointment from own members | Only an active member of the team whose role is Worker, Team Leader or Team Deputy can be appointed. | Leader or deputy appointment |
| Leader must be dismissed before moving | A Team Leader or Team Deputy cannot be moved to or removed from a team until dismissed from the position. | Employee update, team transfer, member removal |
| Single team membership | A user belongs to at most one team. A user who already has a team cannot be added to another one and must be transferred. | Add team members |
| Transfer date not in the future | The effective date of a team transfer must not be later than today. | Team transfer |
| Settle work before leaving a sewing team | Before a member leaves a sewing team, reported output is finalized and unfinished allocated work is recalled from them. | Team transfer, member removal, resignation |
| Resignation requirements | A resigned user must have a resignation date, which cannot be earlier than the start date. A reason is mandatory. | Resignation |
| Only active employees are editable | A resigned user's record cannot be updated, resigned again or unlocked. | Employee update, resignation, account unlock |
| Login eligibility | Sign-in and session renewal require both an Active (not locked) account and an Active employee. | Login, token refresh, every authenticated request |
| Lock requirements | A locked account must record the lock time and a reason. Only an Active account can be locked and only a Locked one unlocked. | Account lock and unlock |
| Session invalidation | Changing a user's role, team or password, locking the account, or recording resignation ends their existing sessions. | Employee, team and account changes |
| Current password required | Changing a password requires the current password, unless the current one is a temporary password. The new password is at most 50 characters and must be confirmed. | Password change |
| Temporary password on reset | A password reset issues a system-generated temporary password and marks the account as using a temporary password until the user changes it. | Password reset, password change |
| Unique team code | Team codes are unique, at most 20 characters, stored in upper case, and use only letters, digits, dot, underscore and hyphen. | Team creation and update |
| Team type locked while staffed | The type of a team cannot change, and the team cannot be discontinued, while it has active members. | Team update and discontinuation |
| Active team required | Members, leaders and deputies can only be assigned to an Active team. | Employee save, team transfer, member addition, appointment |
| Unique grade code | A grade code is unique and consists of 1 to 5 upper-case unaccented letters or digits. | Grade code creation |
| Grade code in use | A grade code that is referenced by a salary level, a user or an evaluation cannot be deleted; it can only be set to Inactive. | Grade code deletion |
| Active grade code for assignment | Only an Active grade code can be proposed or assigned to a worker. | Grade proposal, direct grade setting, import from the attendance machine |
| One salary level per code and date | Each grade code has at most one salary amount per effective date, and the amount is zero or greater. | Salary level creation and update |
| Effective salary levels are immutable | A salary level whose effective date is today or earlier cannot be edited or deleted. An edited level must keep a future effective date. | Salary level update and deletion |
| Grading applies to workers only | A grade can only be proposed for or set on an active Worker. A Team Leader may propose only for workers of their own team. | Grade proposal and direct grade setting |
| Grade must change | The proposed or assigned grade must differ from the worker's current grade. | Grade proposal and direct grade setting |
| One pending proposal per worker | A worker may have only one evaluation awaiting decision. | Grade proposal |
| One evaluation per proposer per day | The same person cannot create two evaluations for the same worker on the same date. | Grade proposal and direct grade setting |
| Reason required for grading | Every grade proposal or direct setting requires a reason of at most 500 characters. | Grade proposal and direct grade setting |
| Decided evaluations are final | Only a Submitted evaluation can be applied or declined. Once Applied or Not Applied it cannot change. | Evaluation decision |
| Applying a grade | An applied evaluation records an effective date and a decision time, and updates the worker's current grade. | Evaluation application, direct grade setting |
| Direct setting closes pending proposals | Setting a grade directly marks the worker's pending proposal as Not Applied with a system note. | Direct grade setting |
| Grade criteria ranges | Minimum efficiency is between 0 and 1000 percent; maximum defect and absence rates are between 0 and 100 percent. Criteria apply only to Active grade codes. | Grade criteria update |
| Single announcement target | Each announcement target names either one team or one role, never both and never neither. | Announcement sending |
| Targets required by scope | An announcement scoped to Team or Role must select at least one team or role, and must reach at least one active recipient other than the sender. | Announcement sending |
| Announcement content limit | Content is required and at most 1,000 characters; priority is Normal or Urgent. | Announcement sending |
| Structured audit values | Old and new values in an audit log entry, when present, must be valid JSON. | Audit log insertion |

## Module 2: Attendance & Meals

| Rule | Description | Enforced On |
| :--- | :--- | :--- |
| Punch validity | A punch has a positive attendance code and a time no earlier than 01/01/2020 and no later than one day after the current time. | Punch synchronization and Excel import |
| Batch size limit | A synchronization batch contains between 1 and 5,000 punches. | Punch synchronization |
| Unique punch | The same attendance code cannot have two punches at the same time, and a source record is stored only once. Duplicates are skipped and counted. | Punch ingestion |
| Punches are immutable | A stored punch cannot have its code or time changed and cannot be deleted; only its link to a user may be set. | Any change to attendance logs |
| Unmapped punches retained | A punch whose code matches no user is stored without a user and linked when the code is mapped. | Punch ingestion, attendance code mapping |
| One-to-one code mapping | A user who already has an attendance code cannot receive a different one through mapping, and the code must exist in the punches or the machine's employee list. | Attendance code mapping |
| One timesheet per day | Each user has at most one daily timesheet per work date. | Timesheet rebuild and adjustment |
| Repeated punch filtering | Punches closer together than the configured duplicate interval are treated as one. The first remaining punch is check-in and the second is check-out. | Timesheet calculation |
| Workday value | Worked hours exclude the lunch break and time outside working hours. A day counts as 1 only when the standard hours are reached, otherwise 0; time after the end of work is recorded as overtime. | Timesheet calculation and adjustment |
| Missing and extra punch flags | A day without a check-out is flagged as missing a punch; a day with more than two distinct punches is flagged as having extra punches. | Timesheet calculation |
| Adjusted days are protected | Rebuilding from punches does not overwrite a timesheet that comes from a manual adjustment. | Timesheet rebuild |
| One adjustment per day | Each user has at most one attendance adjustment per work date. | Adjustment creation |
| Adjustment content | An adjustment requires an active user, a reason of at most 500 characters, and at least a check-in or a check-out time. | Adjustment creation |
| Request-based adjustment | An adjustment of type Approved Request must reference an approved attendance correction request. | Adjustment creation |
| Query date range | The end date must not precede the start date. The range is limited to 62 days for timesheets and 366 days for adjustments. | Timesheet and adjustment search |
| One meal sheet per date | There is at most one daily meal record per date. | Meal record creation |
| One confirmation per team and day | Each team has at most one meal confirmation per daily meal. | Team meal confirmation |
| One registration per person and day | Each user has at most one meal registration per daily meal. | Meal registration seeding |
| Registration requires attendance | Only a user who has punched in that day has a registration and can opt in or out. | Own meal choice, team member meal choice |
| Leader scope | A Team Leader or Deputy can change meal choices only for members of their own team. | Team member meal choice |
| Meal cutoff | Once the meal day is no longer Open, or the cutoff time has passed on that day, registrations, team confirmations and guest counts cannot change. | Meal choice, team confirmation, guest entry |
| Automatic closing | At cutoff, teams that did not confirm are filled from attendance, the office count is calculated and the day becomes Auto Closed. The day is flagged if attendance synchronization is overdue. | Scheduled meal closing |
| Non-negative meal figures | Office count, guest count, team meal count and meal price are zero or greater. | Any save of meal data |
| Price after closing | The meal price can be set only after the day is no longer Open. | Meal price entry |
| Confirmation time | A team meal count with source Confirmed must record the confirmation time. | Team meal confirmation |
| Meal time settings | The reminder time must be earlier than the cutoff time, and the cutoff time must be between 05:00 and 11:00. | Meal settings update |

## Module 3: Product Engineering

| Rule | Description | Enforced On |
| :--- | :--- | :--- |
| Unique product code | Product codes are unique, at most 30 characters, and use only letters, digits, dot, underscore and hyphen. | Product creation and update |
| Product code locked once ordered | The code of a product that appears on any order line cannot change. | Product update |
| Product status transition | A product moves only between Active and Discontinued; the requested change must differ from the current status. | Discontinue and reactivate |
| Image limits | A product has at most 5 extra images, each used once and each with a distinct position from 1 to 5. An uploaded image must be a recognised image file of at most 5 MB (configurable). | Image upload, product save |
| Unique color per product | A product cannot have the same color twice, ignoring letter case. | Specification save and import |
| Unique variant | Each color of a product has at most one variant per size. | Specification save |
| Variants originate from orders | New color and size variants cannot be created on the specification screen; they come from customer orders. | Specification save |
| Unique component name | Component names are unique within a product. | Specification save |
| Component limits | A component is a Panel or a Trim with 1 to 99 pieces per garment. One save holds at most 200 components, 200 variants and 5,000 material norm lines. | Specification save |
| Unique material norm | A color, component and material combination appears only once, and the material must be Active. | Specification save |
| One fabric per panel and color | A panel uses at most one fabric in a given garment color; lining or interlining is declared as a separate component. | Specification save |
| Used items are retired, not deleted | A component or material norm that is already used by production or stock is set to Discontinued instead of being deleted. | Specification save |
| Unique operation code and sequence | Within a product, operation codes and station sequence numbers must not repeat. | Operation creation |
| Operation value ranges | Station sequence is greater than 0; skill level, when given, is 1 to 9; standard time, when given, is greater than 0. | Operation save and import |
| Operation requires active product | An operation can only be added to an Active product. | Operation creation and import |
| Single final sewing step | A product has at most one Active final operation, which must belong to a sewing team. Marking another one moves the flag. | Operation save, reactivation, import |
| Final step cannot be lost | The only final operation of a product cannot be discontinued. | Operation discontinuation |
| Open work blocks discontinuation | An operation with pending allocations or unfinished work on an open order cannot be discontinued. | Operation discontinuation |
| Pricing inputs change by import only | The code, sequence, skill level and standard time of an existing operation can only be changed through the Excel import. | Operation update |
| Component links limited to panels | An operation can be linked only to panel components of its own product. | Operation save and import |
| Unique operation group name | Group names are unique within a product, and an operation can only join a group of the same product. | Group creation, rename and assignment |
| Deleting a group keeps operations | Deleting an operation group leaves its operations ungrouped. | Group deletion |
| All-or-nothing operation import | An import is rejected entirely if any row is invalid, if it declares more than one final step, or if no total price is given. | Operation Excel import |
| Used operations survive replacement | In replace mode, only operations never used by allocation, assignment, output or defects are removed. | Operation Excel import |
| Piece rate set per product | A total price is split across all Active sewing operations of an Active product; every operation needs a skill level and standard time, and none may receive a zero rate. | Rate setting and operation import |
| Total price ceiling | The total price is greater than 0, at most 100,000,000, has at most 2 decimals, and must be lower than the lowest CMT unit price of the product on any open order. | Rate setting and operation import |
| Unique rate per date | Each operation has at most one piece rate per effective date, and the rate is greater than 0. | Rate save |
| One pending price list per product | A new price list cannot be saved while another one is awaiting approval, or for a date that already has an approved rate. | Rate setting and submission |
| Rate lifecycle | A price list moves from Draft to Pending Approval, then to Approved or Rejected. Rejection requires a reason; approval records the approval time. | Submission, approval, rejection |
| Approved rates are immutable | An approved rate cannot be edited or deleted. A price change requires a new rate with a new effective date. | Any change to piece rates |
| Effective rate selection | The rate applied on a date is the approved rate with the latest effective date not after that date. Work cannot be allocated to an operation without one. | Work allocation and output entry |
| Skill factor sequence | Skill factors are declared for consecutive levels starting at 1 (up to 9), each greater than 0, at most 10, with up to 4 decimals. | Skill factor settings update |

## Module 4: Sales Order & Delivery

| Rule | Description | Enforced On |
| :--- | :--- | :--- |
| Unique customer name | No two customers may share the same name. | Customer creation and update |
| Unique partner contact | A phone number or email address may belong to only one business partner, across both customers and suppliers. | Customer and supplier creation and update |
| Mandatory customer contact | A customer requires a name, a valid phone number, a valid email of at most 100 characters and a default address. | Customer creation and update |
| Unique order code | Order codes are unique, at most 30 characters, and use only letters, digits, dot, underscore and hyphen. | Order creation and update |
| Active references for orders | A new order requires an Active customer, and its lines require Active products and variants. | Order creation and update |
| Order date ordering | The due date must be on or after the received date. | Order creation and update |
| Order mandatory content | An order requires at least one color and size line, a delivery address, and material and labour budget percentages between 0 and 100. | Order creation and update |
| Unique variant per order | A product color and size appears on only one line of an order. | Order creation and update |
| Line value ranges | Ordered quantity is 1 to 1,000,000; the CMT unit price is greater than 0 and at most 100,000,000. | Order creation and update |
| Administrator order limits | A new or increased quantity per size and CMT unit price must not exceed the configured maximums (0 means no limit). Unchanged existing values remain valid. | Order creation and update |
| Editable order states | An order can be edited only while New, In Production, In Delivery or Partially Delivered. | Order update |
| Structure locked after start | Once an order is no longer New, its code, customer and received date cannot change, and existing lines cannot be removed or change product, color or size. | Order update |
| Quantity floor | The ordered quantity of a line cannot be reduced below the quantity already cut. | Order update |
| Cancel only new orders | Only a New order can be cancelled, and a reason is required. | Order cancellation |
| Stop only running orders | Only an order that is In Production, In Delivery or Partially Delivered and not fully dispatched can be stopped. A stop reason is required. | Order stop |
| Production start condition | Production can start only for a New order that has received at least part of its materials. | Order production start, confirmation of a semi-finished issue |
| Closing cascade | Cancelling or stopping an order cancels its pending dispatch notes and active KPI targets and closes its unstarted or completable work orders. | Order cancellation and stop |
| Closed orders accept no documents | Cancelled, Stopped, Delivered and Completed orders cannot receive new materials, receipts, issues, dispatches, work orders, team allotments, KPI targets, work allocations or finished goods handovers. | Creation of order-related documents |
| Material status derivation | An order is Awaiting when nothing has been received, Partial while some required material is missing, and Complete when all required quantities are received. | Receipt confirmation, shortage resolution |
| Unique material per order | A material (including its color) is listed only once per order, and it must be Active. | Order material creation, update and import |
| Order material quantities | Required and customer-supplied quantities are zero or greater with at most 3 decimals, and at least one of them is greater than 0. | Order material creation, update and import |
| Received materials are locked | An order material that already has receipts cannot be deleted or switched to another material. | Order material update and deletion |
| Delivery schedule ownership | A delivery schedule date belongs to exactly one purchase order, customer order or request, with a unique sequence number starting at 1. | Delivery schedule save |
| Delivery schedule consistency | A schedule has 1 to 99 deliveries, one date per delivery, and each date is on or after the previous one. | Purchase order, replenishment and customer delivery planning |
| Customer delivery count floor | The number of planned customer deliveries cannot be lower than the number already received. | Customer delivery plan update |
| Dispatch quantity limit | Dispatched quantity per line must be greater than 0 and cannot exceed the quantity still to deliver or the available finished goods stock. | Dispatch note creation |
| Dispatch lines belong to order | Every dispatch line refers to a line of the dispatch note's own order, and each order line appears once. | Dispatch note creation |
| Dispatch delivery date | The planned delivery date is not in the past and at most 366 days ahead. | Dispatch note creation |
| Dispatch lifecycle | Only a Pending dispatch note can be exported, rejected or cancelled; only an In Delivery note can be confirmed as delivered. Rejection requires a reason. | Dispatch actions |
| Signed slip before export | Goods can be exported only after a photo of the signed issue slip is attached. | Dispatch export |
| Delivery method details | An exported note records its delivery method. A company vehicle delivery requires the vehicle, driver and start odometer, and opens a vehicle trip. | Dispatch export |
| Delivery confirmation evidence | Confirming delivery requires a photo of the signed delivery note and a customer received date between the dispatch date and today. | Delivery confirmation |
| Order delivery status | An order becomes Delivered when delivered quantity reaches ordered quantity, otherwise Partially Delivered. | Delivery confirmation |
| Unique plate number | Vehicle plate numbers are valid and unique. | Vehicle creation and update |
| Positive fuel norm | The fuel norm per 100 km is greater than 0, at most 9,999, with up to 2 decimals. | Vehicle creation and update |
| One open trip per vehicle | A vehicle has at most one trip in progress, and only an Active vehicle can start a trip. | Trip start |
| Trip identity and date | The trip date is not in the future, and a vehicle cannot have two trips with the same date and start odometer. | Trip start |
| Single driver source | A trip records either an employee driver or a free-text driver name, not both and not neither. | Trip save |
| Odometer ordering | The start odometer cannot be lower than the previous completed trip's end, and the end must be greater than the start (maximum 9,999,999). | Trip start and completion |
| Fuel evidence | A fuel cost requires a fuel receipt attachment. Fuel use above the norm plus tolerance is flagged. | Trip completion |

## Module 5: Purchasing, Receiving & Requests

| Rule | Description | Enforced On |
| :--- | :--- | :--- |
| Unique supplier name | No two suppliers may share the same name. | Supplier creation and update |
| Mandatory supplier data | A supplier requires a valid phone number, a valid email, an address and at least one supplied material type. | Supplier creation and update |
| Active supplier required | A purchase order can only be created or placed with an Active supplier. | Purchase order creation and placement |
| Purchase line target | A purchase or receipt line refers to either an order material or a stock material, never both, and appears once per document. | Purchase order and receipt save |
| Order material consistency | A purchase order for a customer order can only buy materials declared in that order. | Purchase order creation |
| Purchase quantities and prices | Ordered quantity and unit price are greater than 0; the not-replenished quantity is between 0 and the ordered quantity. | Purchase order save and shortage resolution |
| Order date not in future | The purchase order date cannot be later than today. | Purchase order creation, placement and update |
| Expected delivery window | Expected delivery dates cannot be in the past, before the purchase order date, or after the customer order due date. | Purchase order creation, placement and update |
| Draft-only placement and cancellation | Only a Pending Finalisation purchase order can be placed or cancelled; cancellation requires a reason. | Placement, cancellation |
| Placed orders are identified | A placed purchase order must have a supplier and an order date. | Purchase order save |
| Purchase order edit window | An Ordered purchase order can be edited only within 24 hours of creation, while unpaid and without receipts, and with a reason. | Purchase order update |
| Repricing states | Unit prices can be revised only while Ordered or Partially Received. | Repricing |
| Actual amount for short closure | A Closed Short order needs an actual amount before payment. It cannot exceed the order value or be below what is already paid. | Actual amount entry, payment |
| Returning a payment request | Only a placed, Unpaid order can be returned by the accountant, with a return reason. | Payment return |
| Receipt source | A customer-supplied receipt requires a customer order; a supplier receipt requires a purchase order that is Ordered or Partially Received. | Receipt creation |
| Receipt content | A receipt has at least one line with accepted quantity greater than 0, and no negative quantities. | Receipt creation, update and confirmation |
| Receipt quantity limit | Accepted quantity cannot exceed the quantity still expected from the purchase line or from the customer. | Receipt creation and confirmation |
| Warehouse document date window | Receipt, issue and stocktake dates are not in the future and not more than 7 days in the past. Receipt and issue dates also cannot precede the order or purchase date. | Receipt, issue and stocktake save |
| One pending receipt per material | A material with a receipt awaiting confirmation cannot be put on another receipt. | Receipt creation and update |
| Delivery count limit | Receipts cannot exceed the number of deliveries planned for the purchase order, customer order or replenishment. | Receipt creation and confirmation |
| No receipt after write-off | Customer material closed as not to be replenished cannot be received again. | Receipt creation and update |
| Receipt lifecycle | A receipt can be edited while Pending or Returned, and confirmed or returned only while Pending. Returning requires a reason. Supplementary receipts cannot be edited. | Receipt actions |
| Receipt evidence | Confirming a receipt requires a delivery document photo. | Receipt confirmation |
| Automatic shortage request | A confirmed receipt with missing or defective goods creates one short-delivery request for that receipt. | Receipt confirmation |
| Shortage resolution | A shortage is resolved once, as Replenish or No Replenish. Replenish quantities cannot exceed the shortage and need delivery dates; No Replenish needs a reason. | Shortage resolution |
| Supplementary receipt limit | A supplementary receipt is allowed only for a replenish resolution, is not dated before the request, and cannot exceed the remaining replenish quantity. | Supplementary receipt creation |
| Request creator by type | Spare part, new machine and machine supply requests come from Electricians. Attendance, requisition, repair, defective material and replacement cutting requests come from leaders or deputies of the relevant team type. Material supplements may also come from the Warehouse Keeper, and Other requests from any role. Short-delivery and purchase requests are system generated. | Request creation |
| Request handler | Each request type has a fixed handling role. Only the Other type lets the creator choose the handler (a team leader choice also names the team). | Request creation and processing |
| Request content | Content is required (at most 2,000 characters); a request has at most 50 lines with quantity greater than 0 and no duplicated item. | Request creation and update |
| Request line target | A request line identifies a material, an order line, a component or a free-text item, never both a material and an order line, and must belong to the request's order. | Request line save |
| Target date not in past | The needed-by date of a new request cannot be earlier than today. | Request creation |
| Requisition availability | Requested quantities cannot exceed available stock or, for cutting fabric, the work order's fabric allowance. | Requisition creation and update |
| Pending-only editing | A request can be edited or cancelled only while awaiting approval or processing; system-generated requests cannot be cancelled. | Request update and cancellation |
| Request decision | Approval requires Pending Approval. Rejection is possible while awaiting approval or processing and requires a note. | Approval and rejection |
| Request completion | Only Approved or Pending Processing requests can be completed or marked Not Completed; Not Completed requires a result note. | Request completion |
| One request per source | A receipt has at most one short-delivery request, and a defect record at most one linked request. | Request creation |
| Attachment limits | A file is non-empty, an allowed type, at most 5 MB, with an allowed purpose, and within the per-record file limit for that purpose. | Attachment upload |
| Attachments are retained | Removing an attachment marks it as no longer current instead of deleting it. | Attachment removal |

## Module 6: Warehouse & Inventory

| Rule | Description | Enforced On |
| :--- | :--- | :--- |
| Unique material identity | Material codes are unique, and no two materials share the same name, type and color. | Material creation and update |
| Material attributes by type | Fabric requires a width greater than 0 and at most 3.5 m; other material types require a unit. | Material creation and update |
| Material color locked in use | The color of a material used by norms, orders, documents or stock cannot change. | Material update |
| Discontinued material blocked | A Discontinued material cannot be put on new order materials, purchases or issues. | Document creation |
| One balance per stock item | Each warehouse has at most one balance per item. The material warehouse holds materials; semi-finished and finished warehouses hold order lines; components apply to semi-finished only. | Stock balance creation |
| Non-negative stock | On-hand quantity can never become negative. | Every stock movement |
| Single posting path | Stock quantities and transaction cards change only through the stock posting procedure. | Every stock movement |
| Immutable stock card | Stock transactions can only be added; they cannot be edited or deleted. A movement is never zero. | Any change to stock transactions |
| One movement per source line | A source document line posts to a stock balance only once. | Stock posting |
| Reserved stock | Pending issues and dispatch notes reserve stock; a new document cannot exceed the available quantity. | Issue and dispatch creation |
| Issue target | An issue names an active cutting or sewing team and an open order, consistent with any selected work order or request. Material for a cutting team requires a work order. | Issue creation |
| Issue line kind | A material issue contains only material lines and a semi-finished issue only order lines; lines must belong to the issue's order. | Issue creation |
| Issue quantities | Fabric is issued from 0.01 with at most 2 decimals; other materials and semi-finished sets are whole numbers of at least 1. | Issue creation |
| Materials in scope | Issued materials must belong to the order's materials or the work order's fabric norm; issued components must match the garment color of the order line. | Issue creation |
| Issue within request | An issue made from a request may contain only requested items; semi-finished quantities cannot exceed the requested quantity. | Issue creation |
| One pending issue per request | A request cannot have a second issue while one is awaiting receipt. | Issue creation |
| Semi-finished issue readiness | Semi-finished goods can be issued only to a sewing team allotted the order line, with all required operations assigned to workers. | Issue creation |
| Receipt of issue | Only the receiving team can confirm or reject a Pending Receipt issue. Rejection requires a reason and releases the reservation. | Issue confirmation and rejection |
| Receiver count check | The confirmed quantity is between 0 and the quantity handed over or returned, and any difference requires a reason. An issue confirmation needs at least one line above 0. | Issue, return, semi-finished handover and finished goods handover confirmation |
| Return eligibility | Only cutting and sewing teams return goods; only sewing teams return semi-finished goods, and cutting material returns refer to a work order. | Return creation |
| Return quantity limit | Returned quantity cannot exceed what the team received less what it consumed and already returned. Non-fabric items are returned in whole numbers. | Return creation |
| Pending-only handover actions | Only a Pending return, semi-finished handover or finished goods handover can be confirmed, rejected or cancelled. Rejection requires a reason. | Return and handover actions |
| Return line source | A return linked to an issue may only contain lines of that issue, each item once. | Return creation |
| Stocktake scope | All lines belong to the stocktake's warehouse type, and each item appears once. | Stocktake save |
| Stocktake count rules | Counted quantities are zero or greater, whole numbers outside the material warehouse, and a difference from book quantity requires a note. | Stocktake save |
| Stocktake lifecycle | A stocktake can be edited while Pending Approval or Returned without changing warehouse type; only Pending Approval can be approved or returned with a reason. | Stocktake update, approval, return |
| Stocktake adjustment | Stock is adjusted by counted minus book quantity only on approval. | Stocktake approval |

## Module 7: Cutting & Markers

| Rule | Description | Enforced On |
| :--- | :--- | :--- |
| Marker group composition | A marker group (1 to 20) contains only panels of the product, has at least one component and one color, and has no duplicate entries. | Specification save |
| One fabric per marker group and color | In each color using a marker group, all its panels must share exactly one fabric. | Specification save |
| Panel coverage | In a color that uses marker groups, every panel with fabric belongs to exactly one of those groups, and colors sharing any group share all groups. | Specification save |
| Marker group locked by orders | A marker group that has markers on an order cannot be removed, and its components cannot change while that order is unfinished. | Specification save |
| Unique marker code | A marker code is unique within an order, product and marker group, and is at most 20 characters. | Order marker save and import |
| Marker dimensions | Marker width is greater than 0 and at most 3.5 m; length is greater than 0, at most 99,999.99 m, with up to 2 decimals. | Order marker save and import |
| Marker size ratios | A marker has 1 to 30 size ratios with no duplicate size, and 1 to 999 pieces per ply for each. | Order marker save and import |
| Marker consistency with order | Markers can be saved only for an order that is not closed and a product it contains. The marker group must have fabric declared, and every ratio size must be ordered in the colors using that group. | Order marker save and import |
| Work order preconditions | The order must not be closed, the cutting team must be active, and the due date cannot precede the order received date or, when changed, be in the past. | Work order creation and update |
| Work order lines | Each order line and component appears once. Lines must belong to the work order's order and product, and the component must be a panel with fabric in that color. | Work order creation and update |
| Work order limits | Planned quantity per line is 1 to 1,000,000, with at most 1,000 lines. Fabric tolerance is 0 to 100 percent with up to 2 decimals. | Work order creation and update |
| Work order edit lock | A work order can be updated or cancelled only while Open with no cutting lays and no material issues. | Work order update and cancellation |
| Work order progression | A work order moves from Open to Cutting on its first lay, and ends as Completed or Cancelled. | Cutting lay creation, work order completion and cancellation |
| Replacement work order source | A replacement work order comes from an approved replacement cutting request, at most once per request. Its lines identify order line and component and cover a single product. | Replacement work order creation |
| Automatic completion | A work order is completed when the warehouse has confirmed at least the planned quantity of every line; a linked replacement request is then completed. | Semi-finished handover confirmation |
| Closing short | Only a Cutting work order not yet fully received can be closed short, with no pending handover or material return and all cut pieces handed over and confirmed. A shortfall requires a reason. | Work order close |
| Lay ownership and date | A team records lays only for its own, non-cancelled work orders. The lay date is not in the future or before the work order's creation, and the shift is Morning, Afternoon or Overtime. | Cutting lay creation and update |
| Unique lay sequence | A team cannot have two lays with the same date, shift and sequence number. | Cutting lay creation and update |
| Lay lines | Lay lines belong to the work order, appear once, and have an actual quantity of 1 to 100,000. | Cutting lay creation and update |
| Lay fabric usage | The fabrics reported are exactly those required by the lay lines, each once. Used length is greater than 0, at most 10,000 m, with up to 2 decimals, and within the fabric still held for the work order. | Cutting lay creation and update |
| Over-cut limit | Cumulative cut quantity cannot exceed the planned quantity plus the configured surplus percentage. Exceeding the plan within tolerance raises a warning only. | Cutting lay creation and update |
| Lay lock | A lay can be changed only while Recorded; it becomes Locked once cut pieces are handed over. | Cutting lay update and deletion, handover creation |
| Cut handover quantity | A team hands over only its own work order's lines, each once, with a quantity greater than 0 and not above what was cut and not yet handed over. | Semi-finished handover creation |

## Module 8: Sewing, KPI & Quality Control

| Rule | Description | Enforced On |
| :--- | :--- | :--- |
| Unique team allotment | A sewing team is allotted to an order line at most once, and only active sewing teams can be allotted. | Order line team allotment |
| New order progress gate | A team receives a new order only after the warehouse progress of its current order reaches the configured percentage. | Order line team allotment |
| Allotment removal | An allotment cannot be removed once the team has received semi-finished goods for that color and size, or if it is the team's last line of a product that already has assignments or KPI targets. | Order line team allotment |
| Allotment before sewing work | A team can have KPI targets, operation assignments, work allocations, output, defects and semi-finished issues only for order lines allotted to it. | All sewing production entries |
| KPI target preconditions | The order is open, the team is valid and allotted, and the product belongs to the order. Only an Active target can be edited, cancelled or finished. | KPI target actions |
| KPI period | The end date is not before the start date and the period is shorter than 366 days. The start cannot precede the order received date, and changed dates cannot be in the past. | KPI target creation and update |
| No overlapping KPI targets | Non-cancelled targets for the same order, product and team cannot overlap or share a start date. | KPI target creation and update |
| KPI quantities | A target has at most 500 unique order lines, each above 0, with a total of at most 1,000,000. A line target cannot exceed the ordered quantity left after other targets or fall below actual results. | KPI target creation and update |
| KPI daily plan | Each date appears once, lies within the target period and has a quantity above 0. The daily total cannot exceed, and the target total cannot fall below, the planned sum. | KPI daily plan save |
| KPI past days locked | Past days of a KPI plan cannot change, and today can change only before the configured cutoff time. | KPI target and daily plan update |
| KPI material availability | Remaining planned quantity cannot exceed the semi-finished goods available to the team. | KPI daily plan save |
| KPI closure | A target can be finished only when nothing blocks it. It is then Closed with a result of Achieved or Not Achieved. | KPI target finish |
| Operation assignment eligibility | The order is open, the operation is an Active sewing operation with an approved rate on an allotted product, and the worker is active in the team. | Operation assignment and copy |
| One open assignment | A worker has at most one open assignment per team, order and operation. The end date cannot precede the start date. | Operation assignment |
| Allocation eligibility | Work is allocated only to an active worker of the leader's team who is not QA/QC, on an operation of the line's product. A handover requires an Active sewing operation. | Work handover and retrieval |
| Allocation movement | Quantity is greater than 0. A retrieval requires a reason code and a handover has none. | Work handover and retrieval |
| Handover within semi-finished sets | Handover requires received semi-finished sets, and the total allocated per operation cannot exceed the sets received. | Work handover |
| Retrieval limit | A retrieval cannot exceed what the worker holds or reduce the allocation below reported output. | Work retrieval |
| Allocation confirmation | Only a Pending movement can be confirmed or rejected, for the full quantity. Rejection and confirmation on a worker's behalf require a reason; handovers are auto-confirmed after 60 minutes; a batch holds at most 100. | Allocation confirmation |
| Daily allocation | Daily allocation applies to today only, with at most 500 unique worker, line and operation entries of 0 to 100,000. Reducing a quantity requires a reason. | Daily allocation save |
| Unique output record | There is one output record per date, shift, team, order line, operation and worker. | Output entry |
| Output eligibility | The date is not in the future or before the order received date, the operation is Active and belongs to the product, and the worker is active in the team. Missing attendance only warns. | Output entry |
| Output rate lock | Output requires an approved rate effective on the work date, and that rate is stored on the record. | Output entry |
| Output within allocation | Total output cannot exceed the confirmed allocation less output error deductions, unless the leader confirms transferring the excess from other workers. Quantity is at most 1,000,000 and 0 removes the record. | Output entry |
| Output edit window | Output can be edited until the end of the next working day (Sunday skipped); afterwards only a Manager may change it, with a reason. | Output update |
| Defect classification | A defect is Rework, Scrap, Output Error or QC Loss with a listed reason; reason Other requires a note. Quantity is 1 to 1,000,000 and the date is not in the future or before the order received date. | Defect recording and update |
| Defect quantity limit | Scrap and rework cannot exceed the garments on the line; an output error cannot exceed the worker's output that day less earlier deductions. | Defect recording, update and cancellation |
| Defect operation and rate | Every defect except QC Loss requires an operation; Scrap and Output Error also require an approved rate. | Defect recording |
| QC loss | A QC Loss has no operation or rate, names a QA/QC person as responsible, cannot exceed the finished goods the team holds, creates a negative QC batch and cannot change type. | QC loss recording and update |
| Defect correction window | Only Recorded or Confirmed defects can be edited or cancelled: within 24 hours, or later by a Manager with a reason. Closed orders and defects with an active replacement cutting request are locked. Cancellation needs a reason. | Defect update and cancellation |
| Unique QC batch | There is one QC batch per date, shift, time, team and order line, and at most one per defect record. | QC batch entry |
| QC batch limits | Quantity is above 0 (negative only when generated by QC Loss) and within the garments on the line. The date is not in the future or before the order received date. | QC batch entry and update |
| QC batch protection | A batch can be changed only within the edit window, never when system generated, and cannot fall below the quantity already handed to the warehouse. | QC batch update and deletion |
| Finished goods handover quantity | Lines belong to the order and product and appear once; quantity is above 0 and cannot exceed QC-passed goods not yet handed over. | Finished goods handover creation |

## Module 9: Finance & Payroll

| Rule | Description | Enforced On |
| :--- | :--- | :--- |
| Unique accounting month | There is one accounting period per month (YYYY-MM). Its end is not before its start, and a Locked period records the lock time. | Period creation and locking |
| Locked month freezes data | In a locked month, new punches are skipped and attendance adjustments, output, defects, QC batches, monthly costs and payroll imports are blocked. | Any change to dated records of that month |
| Cost classification | A cost has a listed category and is Fixed or Variable. A Variable cost requires an existing product; a Fixed cost cannot name one. | Monthly cost import and row save |
| Cost value ranges | Amount is 0 to 100,000,000,000 with up to 2 decimals; quantity is 0 to 1,000,000. | Monthly cost import and row save |
| Unique cost line | A category and product combination appears only once per month. | Monthly cost import and row save |
| Cost import replaces the month | A new import replaces all cost rows of the month. Invalid and duplicate rows are skipped, and the import is rejected when no row is valid. | Monthly cost import |
| Break-even preconditions | Only an Admin can run break-even analysis, for a month with approved payroll, entered monthly costs and revenue data. Each run is kept as a separate result. | Break-even calculation |
| One payroll per month | A period has at most one payroll, and each employee at most one payslip in it. | Payroll import |
| Payroll import window | Import is allowed only for an open period with no payroll yet, or one that is Draft or Rejected. | Payroll import |
| Payroll row validation | A row requires an active existing employee, net pay, 0 to 31 work days and at least one pay item. Invalid and repeated rows are skipped; a grade mismatch only warns. | Payroll import |
| Payslip balance | The sum of payslip items must equal net pay within a tolerance of 1,000 VND. | Payroll import |
| Payroll lifecycle | A Draft with at least one payslip can be submitted. Only Pending Approval can be withdrawn, approved or rejected; rejection requires a reason. | Payroll actions |
| Approval locks the month | Approval records the approval time and locks the period. Only an Approved payroll can be reopened, with a reason, returning it to Draft and unlocking the month. | Payroll approval and reopening |
| Final amount first | A customer order accepts payments only after its final amount is set, and changing that amount requires a reason. | Final amount entry, order payment creation |
| Order payment range | A payment is not zero (it may be negative), is not future dated and is Cash or Bank Transfer. Total paid stays between 0 and the final amount, which may itself be negative. | Order payment creation and update, final amount change |
| Purchase payment preconditions | Payment is allowed only for a placed order that is Unpaid or Partially Paid, with a payment method, a date not in the future and a payment proof attachment. | Payment confirmation |
| Purchase payment limit | A payment is greater than 0 and the total paid cannot exceed the order value, or the actual amount when closed short. | Payment confirmation and correction |
| Financial correction window | Final amounts, order payments, purchase payments and actual amounts can be corrected only within 24 hours of first entry, with a reason. | Financial record update |
