// Tab Audit Trail memakai renderer bersama hris_audit_trail.js
frappe.ui.form.on("HRIS Leave Balance", {
    refresh(frm) {
        if (window.hris && hris.audit && hris.audit.render) {
            hris.audit.render(frm);
        }
    },
});

frappe.ui.form.on("HRIS Leave Balance", {
    onload(frm) {
        if (!frm.is_new()) return;
        frappe.call("hris.hris_attendance.services.saldo_cuti.jatah_default").then((r) => {
            if (r.message) frm.set_value("allocated", r.message);
        });
    },
});
