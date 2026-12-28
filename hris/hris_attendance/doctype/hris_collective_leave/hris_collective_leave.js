// Tab Audit Trail memakai renderer bersama hris_audit_trail.js
frappe.ui.form.on("HRIS Collective Leave", {
    refresh(frm) {
        if (window.hris && hris.audit && hris.audit.render) {
            hris.audit.render(frm);
        }
    },
});

frappe.ui.form.on("HRIS Collective Leave", {
	refresh(frm) {
		if (frm.doc.docstatus !== 1) return;
		frm.add_custom_button(__("Terapkan Ulang ke Absensi"), () => {
			frappe.call({
				method: "hris.hris_attendance.services.cuti_lebaran.terapkan_ulang",
				args: { nama_cl: frm.doc.name },
				freeze: true,
				callback: ({ message }) => frappe.msgprint(
					message == null ? __("Diproses di antrean.") : __("{0} hari diterapkan.", [message])
				),
			});
		});
	},
});
