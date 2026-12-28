frappe.listview_settings["HRIS Leave Balance"] = {
	onload(listview) {
		if (!frappe.model.can_create("HRIS Leave Balance")) return;
		const modul = "hris.hris_attendance.services.impor_sisa_cuti";

		listview.page.add_inner_button(__("Unduh Template Sisa Cuti"), () => {
			frappe.prompt(
				{ fieldname: "tahun", fieldtype: "Int", label: __("Untuk tahun"), default: 2027, reqd: 1 },
				(v) => window.open(`/api/method/${modul}.unduh_template?tahun=${v.tahun}`),
				__("Template Sisa Cuti")
			);
		});

		listview.page.add_inner_button(__("Impor Sisa Cuti"), () => {
			const d = new frappe.ui.Dialog({
				title: __("Impor Sisa Cuti"),
				fields: [
					{ fieldname: "tahun", fieldtype: "Int", label: __("Untuk tahun"), default: 2027, reqd: 1 },
					{ fieldname: "file_url", fieldtype: "Attach", label: __("Berkas .xlsx atau .csv"), reqd: 1 },
				],
				primary_action_label: __("Periksa"),
				primary_action(v) {
					frappe.call({
						method: `${modul}.impor`,
						args: { ...v, terapkan: 0 },
						freeze: true,
						callback({ message: h }) {
							let teks = __("Baru: {0}, diubah: {1}, dilewati (kosong): {2}", [h.baru, h.diubah, h.kosong]);
							if (h.galat.length) {
								const daftar = h.galat.slice(0, 20).map(frappe.utils.escape_html).join("<br>");
								frappe.msgprint({
									title: __("Ada {0} kesalahan, tidak ada yang disimpan", [h.galat.length]),
									message: `${teks}<br><br>${daftar}`,
									indicator: "red",
								});
								return;
							}
							frappe.confirm(`${teks}<br>${__("Simpan sekarang?")}`, () => {
								frappe.call({
									method: `${modul}.impor`,
									args: { ...v, terapkan: 1 },
									freeze: true,
									freeze_message: __("Menyimpan..."),
									callback({ message: r }) {
										d.hide();
										frappe.msgprint(__("{0} saldo cuti disimpan.", [r.disimpan]));
										listview.refresh();
									},
								});
							});
						},
					});
				},
			});
			d.show();
		});
	},
};
