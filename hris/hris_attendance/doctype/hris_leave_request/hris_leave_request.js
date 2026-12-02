// Tab Audit Trail memakai renderer bersama hris_audit_trail.js
frappe.ui.form.on("HRIS Leave Request", {
    refresh(frm) {
        if (window.hris && hris.audit && hris.audit.render) {
            hris.audit.render(frm);
        }
    },
});
