frappe.ui.form.on("HRIS Employee Folder", {
    refresh(frm) {
        hris.audit.render(frm);
    },
});
