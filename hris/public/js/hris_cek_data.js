// Checklist "Sudah Dicek" dan pilih foto dari server, dipakai kartu HRIS Employee.
// Tidak muncul di site yang belum migrate (field belum ada).
(function () {
    "use strict";
    frappe.provide("hris.cek");

    const S = "hris.hris_employee_data.services.";
    const esc = (v) => frappe.utils.escape_html(v === null || v === undefined ? "" : String(v));
    const boleh = (frm) =>
        !!(frm.fields_dict.foto_dicek && window.hris && hris.dokumen && hris.dokumen.boleh());

    function tombol(frm, field, label) {
        const sudah = !!frm.doc[field];
        return (
            `<button type="button" class="btn btn-xs ${sudah ? "btn-success" : "btn-default"} hc-tandai" ` +
            `data-field="${field}" data-nilai="${sudah ? 0 : 1}" style="margin:6px 6px 0 0">` +
            `${sudah ? "&#10003; " : "&#9744; "}${label}</button>`
        );
    }

    hris.cek.html = function (frm) {
        if (!boleh(frm)) {
            return { foto: "", centang: "" };
        }
        return {
            foto: '<button type="button" class="btn btn-xs btn-default hc-foto">Foto dari server</button>',
            centang:
                "<div>" +
                tombol(frm, "foto_dicek", "Foto Sudah Dicek") +
                tombol(frm, "dokumen_dicek", "Dokumen Sudah Dicek") +
                "</div>",
        };
    };

    function belum_disimpan(frm) {
        if (frm.is_dirty()) {
            frappe.msgprint(__("Simpan dulu perubahan pada form ini."));
            return true;
        }
        return false;
    }

    function pilih_foto(frm) {
        const d = new frappe.ui.Dialog({
            title: __("Foto untuk {0}", [esc(frm.doc.employee_name)]),
            size: "large",
            fields: [
                { fieldname: "cari", fieldtype: "Data", label: __("Cari nama file (kosongkan untuk usulan)") },
                { fieldname: "daftar", fieldtype: "HTML" },
            ],
            primary_action_label: __("Cari"),
            primary_action: () => muat(),
        });
        const $w = d.fields_dict.daftar.$wrapper;

        function muat() {
            $w.html('<p class="text-muted">Mencari foto...</p>');
            frappe
                .call({ method: S + "foto_pilih.usulan", args: { employee: frm.doc.name, cari: d.get_value("cari") || "" }, type: "GET" })
                .then((r) => {
                    const rows = r.message || [];
                    $w.html(
                        rows.length
                            ? '<div style="display:flex;flex-wrap:wrap;gap:12px">' +
                                  rows
                                      .map(
                                          (x) =>
                                              `<div style="width:170px;text-align:center"><img src="data:image/jpeg;base64,${x.gambar}" style="max-width:160px;max-height:160px">` +
                                              `<div class="small" style="word-break:break-word">${esc(x.berkas)}</div>` +
                                              `<button type="button" class="btn btn-xs btn-primary hc-pakai" data-berkas="${esc(x.berkas)}">Pakai</button></div>`
                                      )
                                      .join("") +
                                  "</div>"
                            : '<p class="text-muted">Tidak ada foto yang mirip. Coba cari dengan sebagian nama.</p>'
                    );
                });
        }
        $w.on("click", ".hc-pakai", function () {
            frappe
                .call({ method: S + "foto_pilih.pakai", args: { employee: frm.doc.name, berkas: $(this).attr("data-berkas") }, type: "POST", freeze: true })
                .then(() => {
                    d.hide();
                    frm.reload_doc();
                });
        });
        d.show();
        muat();
    }

    hris.cek.pasang = function (frm, $kartu) {
        $kartu.on("click", ".hc-foto", () => {
            if (!belum_disimpan(frm)) {
                pilih_foto(frm);
            }
        });
        $kartu.on("click", ".hc-tandai", function () {
            if (belum_disimpan(frm)) {
                return;
            }
            const args = { employee: frm.doc.name, bagian: $(this).attr("data-field"), nilai: $(this).attr("data-nilai") };
            const kirim = () =>
                frappe.call({ method: S + "cek_data.tandai", args: args, type: "POST" }).then(() => frm.reload_doc());
            if (args.bagian === "dokumen_dicek" && args.nilai === "1") {
                frappe.confirm(__("Semua folder karyawan ini ditandai Sudah Dicek. Sudah diperiksa?"), kirim);
            } else {
                kirim();
            }
        });
    };
})();
