using Microsoft.AspNetCore.Identity;
using ShippingPortal.Api.Models.Lookups;

namespace ShippingPortal.Api.Models.Identity;

public class ApplicationUser : IdentityUser
{
    public string DisplayName { get; set; } = "";
    public bool IsActive { get; set; } = true;

    // Every JWT carries this as a claim. Bumping it (via "Revoke
    // Sessions") instantly invalidates every token already issued to
    // this user, regardless of how much time is left on it — the
    // actual mechanism behind stolen-device / offboarding response.
    public int SessionVersion { get; set; } = 1;

    // Updated on every authenticated request (see OnTokenValidated in
    // Program.cs) — used to approximate "Live Now" (recent activity)
    // and "Last Used" on the User Activity report.
    public DateTime? LastActivityAt { get; set; }
    // Incremented once per successful login — a simple, honest proxy
    // for how often an account is actually used.
    public int LoginCount { get; set; } = 0;

    public ICollection<UserBusinessUnitAccess> BusinessUnitAccess { get; set; }
        = new List<UserBusinessUnitAccess>();
}

public enum AccessLevel
{
    Read = 0,
    ReadWrite = 1
}

public class UserBusinessUnitAccess
{
    public int Id { get; set; }
    public string UserId { get; set; } = "";
    public ApplicationUser? User { get; set; }
    public int BusinessUnitId { get; set; }
    public BusinessUnit? BusinessUnit { get; set; }
    public AccessLevel AccessLevel { get; set; } = AccessLevel.Read;
}

public static class AppRoles
{
    public const string IpUser = "IP_User";             // Import/Procurement — full ops access, BU-scoped
    public const string IpSupervisor = "IP_Supervisor";  // same as IP_User + Clearance module edit, BU-scoped
    public const string ClrUsr = "CLR_Usr";              // Clearance team — edits Clearance module, sees all BUs
    public const string ClrSupervisor = "CLR_Supervisor"; // same as CLR_Usr, sees all BUs
    public const string Bu = "BU";                       // business stakeholder, view-only, BU-scoped
    public const string Treasury = "Treasury";           // view-only across Shipments/Dues/Clearance, all BUs
    public const string CorpFinance = "CorpFinance";     // narrow: view-only Supplier/Bank Dues + Clearance, all BUs
    public const string Manager = "Manager";             // broad view + Settings edit, all BUs
    public const string SuperUser = "SuperUser";         // full access everywhere, creates users
    public const string LogisticsOfficer = "LogisticsOfficer"; // warehouse allocation + truck loading, all BUs
    public const string Coordinator = "Coordinator";     // Clearance-dept client contact — owns the Move Type / Internal-External decision, shares the Logistics box's gated queue, all BUs
    public const string CPricing = "CPricing";           // C Pricing data-entry role — locked to the C Pricing pages only, all BUs

    // NOTE: LogisticsOfficer was previously missing from this array, which
    // meant IdentitySeeder never created the role in AspNetRoles and it
    // could never actually be assigned to a user — fixed here alongside
    // adding Coordinator, since both are needed for the Logistics module
    // confidentiality redesign to be testable at all.
    public static readonly string[] All = { IpUser, IpSupervisor, ClrUsr, ClrSupervisor, Bu, Treasury, CorpFinance, Manager, SuperUser, LogisticsOfficer, CPricing, Coordinator };

    // Roles limited to their assigned Business Unit(s) — everyone else sees all BUs.
    public static readonly string[] BuScopedRoles = { IpUser, IpSupervisor, Bu };

    // Reusable comma-joined role groups for [Authorize(Roles = "...")].
    public const string OrdersShipmentsEditors = IpUser + "," + IpSupervisor + "," + SuperUser;
    public const string OrdersShipmentsViewers = IpUser + "," + IpSupervisor + "," + SuperUser + "," + Bu + "," + Treasury + "," + Manager;

    // The PO and Shipment status dashboards (DashboardsController.GetPurchaseOrders /
    // GetShipments) — both already BU-scope their query for any BU-scoped role
    // (BuAccessService), so IpUser/IpSupervisor seeing this list is safe and, per
    // their day-to-day ops role, expected. Fixed 2026-09-14: these two endpoints
    // had their own one-off inline role list that predated OrdersShipmentsViewers
    // and never got IpUser/IpSupervisor added to it, unlike every other
    // viewer-role group in this file — Treasury added 2026-10-20 (view-only, sees all BUs, same as its
    // access to the Shipments/Orders lists). This constant intentionally keeps
    // CorpFinance (already granted here) rather than switching to
    // OrdersShipmentsViewers wholesale, which would have silently dropped it.
    public const string PoShipmentDashboardViewers = IpUser + "," + IpSupervisor + "," + Manager + "," + SuperUser + "," + Bu + "," + CorpFinance + "," + Treasury;

    public const string ClearanceEditors = ClrUsr + "," + ClrSupervisor + "," + SuperUser;
    // CPricing added 2026-09-21: view-only access to the Clearance screen and
    // Clearance Dashboard (DashboardsController.GetUnderClearance uses this
    // same constant) — the menu already linked here unconditionally for every
    // role, but CPricing-only users were bounced by a 403 underneath it, and
    // separately by cPricingLockGuard on the frontend (see app.routes.ts).
    // Deliberately not added to ClearanceEditors — CPricing stays a viewer
    // here, same as Bu/Treasury/CorpFinance.
    public const string ClearanceViewers = IpUser + "," + IpSupervisor + "," + ClrUsr + "," + ClrSupervisor + "," + Bu + "," + Treasury + "," + CorpFinance + "," + Manager + "," + SuperUser + "," + CPricing;

    // Clearance screen (list, detail, every section's GET) — ClearanceViewers
    // plus Coordinator, who gets a READ-ONLY view of the whole screen. Added as a
    // separate constant (not folded into ClearanceViewers) on purpose:
    // ClearanceViewers also guards the Clearance dashboards, FZ Inventory and
    // Withdrawal screens, which Coordinator must NOT see.
    public const string ClearanceScreenViewers = ClearanceViewers + "," + Coordinator;

    // Truck & Containers section only — the one part of the Clearance screen
    // Coordinator may edit (alongside the Clearance team). Everything else on
    // that screen stays on ClearanceEditors.
    public const string ClearanceTruckEditors = ClearanceEditors + "," + Coordinator;

    // Logistics Delay Log: who may write entries (Clearance team + Coordinator,
    // same people as Truck & Containers) and who may read them (the Logistics box
    // roles plus the Clearance team). LogisticsOfficer and Manager are view-only.
    public const string DelayLogEditors = ClearanceTruckEditors;
    public const string DelayLogViewers = LogisticsOfficer + "," + Coordinator + "," + Manager + "," + SuperUser + "," + ClrUsr + "," + ClrSupervisor;

    public const string ShipmentDetailsViewers = IpUser + "," + IpSupervisor + "," + ClrUsr + "," + ClrSupervisor + "," + Bu + "," + Treasury + "," + Manager + "," + SuperUser;

    public const string SettingsViewers = Manager + "," + SuperUser;

    // Correcting descriptive fields on an existing PO / Shipment (Origin,
    // Incoterm, ETA, vessel, HS codes ...) — deliberately narrower than
    // OrdersShipmentsEditors: day-to-day IP users can create and update, but
    // only Manager/SuperUser may rewrite what was originally registered.
    public const string RecordCorrectors = Manager + "," + SuperUser;

    public const string SupplierDuesEditors = IpUser + "," + IpSupervisor + "," + SuperUser;
    public const string SupplierDuesViewers = IpUser + "," + IpSupervisor + "," + SuperUser + "," + Bu + "," + Treasury + "," + CorpFinance + "," + Manager;

    public const string BankDuesEditors = IpUser + "," + IpSupervisor + "," + SuperUser;
    public const string BankDuesViewers = IpUser + "," + IpSupervisor + "," + SuperUser + "," + Treasury + "," + CorpFinance + "," + Manager;

    // Full read/write access to the Pay Bank Dues screen specifically —
    // a deliberately different set from the general BankDuesEditors above.
    public const string PayBankDuesUsers = IpUser + "," + IpSupervisor + "," + Treasury + "," + CorpFinance + "," + SuperUser;

    // Warehouse allocation, truck loading / allocation and truck movements.
    // Coordinator is included: they work the same Logistics box queue and
    // own the Internal / External truck decision, but were previously
    // rejected (HTTP 403 -> "Could not save allocation.") on every write here.
    public const string LogisticsEditors = LogisticsOfficer + "," + Coordinator + "," + SuperUser;

    // Logistics master data: Drivers, Trucks, Warehouses, Logistics Cities,
    // External Transporters. Coordinator edits these from "Logistics - Settings";
    // Manager/SuperUser from the main Settings screen. LogisticsOfficer is
    // deliberately not included (they allocate/load, they don't maintain lists).
    public const string LogisticsSettingsEditors = Coordinator + "," + Manager + "," + SuperUser;
    public const string LogisticsViewers = LogisticsOfficer + "," + Coordinator + "," + Manager + "," + SuperUser;

    // NOTE: LogisticsRevealEditors (Coordinator + Manager + SuperUser) used
    // to gate the Logistics visibility-settings screen (arrival lead time /
    // pre-clearance Cat-Qty reveal / post-delivery re-hide days). Removed —
    // that screen moved out of the Logistics box into the general Settings
    // module, since giving Coordinator edit access to it was the actual bug:
    // it let Coordinator widen their own reveal window and see shipments
    // earlier than the visibility design intends. It now uses the same
    // Manager+SuperUser-only rule as every other Settings edit endpoint
    // (see LogisticsVisibilitySettingsController).

    // C Pricing pages (working table, history, C_Cat/C_Type mini-settings) —
    // deliberately excludes Treasury/CorpFinance: this feature moved out of
    // Finance's visibility entirely, not just added alongside it.
    public const string CPricingUsers = CPricing + "," + Manager + "," + SuperUser;

    // MOT Certificates dashboard — monitors ShipmentMot.ApprovalDate /
    // OffshoreApprovedPiNumber for upcoming expiry. Scoped to IP +
    // Clearance roles as requested, plus Manager/SuperUser — every other
    // viewer group in this file includes that admin escape hatch, so this
    // one does too rather than being the one exception.
    public const string MotCertificateViewers = IpUser + "," + IpSupervisor + "," + ClrUsr + "," + ClrSupervisor + "," + Manager + "," + SuperUser;

    // Marine Insurance dashboard — "Finance & IP Users" per the request:
    // Finance = Treasury + CorpFinance, IP = IpUser + IpSupervisor, plus
    // the usual Manager/SuperUser admin escape hatch every other viewer
    // group in this file includes. Deliberately excludes Clearance/BU/
    // Coordinator/CPricing/LogisticsOfficer — this dashboard is a
    // Finance/IP-only view, not a general Shipments screen.
    public const string MarineInsuranceViewers = IpUser + "," + IpSupervisor + "," + Treasury + "," + CorpFinance + "," + Manager + "," + SuperUser;
}
