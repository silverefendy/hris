// Dokumen karyawan: daftar berkas dari folder file server yang disambungkan ke HRIS Employee.
// Muncul hanya bila user boleh membaca HRIS Employee Folder (site yang belum migrate: tidak muncul).
(function () {
    "use strict";
    frappe.provide("hris.dokumen");

    const M = "hris.hris_employee_data.services.dokumen_folder.";
    const esc = (v) => frappe.utils.escape_html(v === null || v === undefined ? "" : String(v));

    function panggil(nama, args, type) {
        return frappe.call({ method: M + nama, args: args, type: type || "GET" }).then((r) => r.message);
    }
    function tautan(folder, nama, employee, unduh) {
        const q = new URLSearchParams({ folder: folder, nama: nama, employee: employee, unduh: unduh ? 1 : 0 });
        return "/api/method/" + M + "buka?" + q.toString();
    }
    function ukuran(n) {
        return n >= 1048576 ? (n / 1048576).toFixed(1) + " MB" : Math.max(1, Math.round(n / 1024)) + " KB";
    }
    function tabel(folder, berkas, employee) {
        if (!berkas.length) {
            return '<p class="text-muted">Tidak ada berkas PDF atau gambar di folder ini.</p>';
        }
        const baris = berkas
            .map(
                (b) =>
                    `<tr><td>${esc(b.nama)}</td><td>${esc(frappe.datetime.str_to_user(b.tanggal))}</td>` +
                    `<td>${ukuran(b.ukuran)}</td><td class="text-right">` +
                    `<a href="#" class="hd-buka" data-folder="${esc(folder)}" data-nama="${esc(b.nama)}" data-employee="${esc(employee)}">Buka</a> &middot; ` +
                    `<a href="${esc(tautan(folder, b.nama, employee, true))}">Unduh</a></td></tr>`
            )
            .join("");
        return `<table class="table table-bordered table-sm"><thead><tr><th>Nama berkas</th><th>Tanggal</th><th>Ukuran</th><th></th></tr></thead><tbody>${baris}</tbody></table>`;
    }

    function lihat(folder, nama, employee) {
        frappe.call({
            method: M + "lihat",
            args: { folder: folder, nama: nama, employee: employee },
            type: "POST",
            freeze: true,
            freeze_message: __("Membuka berkas..."),
        }).then((r) => {
            const biner = atob(r.message);
            const data = new Uint8Array(biner.length);
            for (let i = 0; i < biner.length; i++) {
                data[i] = biner.charCodeAt(i);
            }
            const ext = nama.split(".").pop().toLowerCase();
            const tipe = ext === "pdf" ? "application/pdf" : ext === "png" ? "image/png" : "image/jpeg";
            const url = URL.createObjectURL(new Blob([data], { type: tipe }));
            const d = new frappe.ui.Dialog({ title: esc(nama), size: "extra-large", fields: [{ fieldname: "isi", fieldtype: "HTML" }] });
            const tampilan =
                ext === "pdf"
                    ? `<iframe src="${url}" style="width:100%;height:75vh;border:0"></iframe>`
                    : `<div style="max-height:75vh;overflow:auto"><img src="${url}" style="max-width:100%"></div>`;
            d.fields_dict.isi.$wrapper.html(tampilan);
            d.onhide = () => URL.revokeObjectURL(url);
            d.show();
        });
    }

    $(document)
        .off("click.hdbuka")
        .on("click.hdbuka", ".hd-buka", function (e) {
            e.preventDefault();
            const $a = $(this);
            lihat($a.attr("data-folder"), $a.attr("data-nama"), $a.attr("data-employee"));
        });

    function blok(f, employee) {
        const otomatis = f.status === "Otomatis";
        let isi = tabel(f.folder, f.berkas, employee);
        if (f.hilang) {
            const calon = (f.lama ? [] : f.pindahan)
                .map((p) => `<li>${esc(p)} <button type="button" class="btn btn-xs btn-default hd-pindah" data-folder="${esc(p)}">Pakai folder ini</button></li>`)
                .join("");
            isi = '<p class="text-danger">Folder tidak ditemukan (mungkin diganti nama atau dipindah).</p>' + (calon ? `<ul>${calon}</ul>` : "");
        }
        return (
            `<div class="hd-blok" data-name="${esc(f.name)}" style="margin-bottom:18px">` +
            `<div><b>${esc(f.folder)}</b> ` +
            `<span class="indicator-pill ${otomatis ? "orange" : "green"}">${otomatis ? "Otomatis, belum dicek" : "Sudah dicek"}</span> ` +
            (f.lama ? `<span class="text-muted">dari data lama ${esc(f.lama)}</span>` : "") +
            (otomatis && !f.lama ? '<button type="button" class="btn btn-xs btn-default hd-cek">Sudah Dicek</button> ' : "") +
            (f.lama ? "" : '<button type="button" class="btn btn-xs btn-default hd-lepas">Lepas</button>') +
            `</div>${isi}</div>`
        );
    }

    function pilih_folder(frm, selesai) {
        const d = new frappe.ui.Dialog({
            title: __("Pilih Folder untuk {0}", [esc(frm.doc.employee_name)]),
            size: "large",
            fields: [
                { fieldname: "cari", fieldtype: "Data", label: __("Cari nama folder (kosongkan untuk usulan)") },
                { fieldname: "daftar", fieldtype: "HTML" },
            ],
            primary_action_label: __("Cari"),
            primary_action: () => muat(0),
            secondary_action_label: __("Muat ulang daftar folder"),
            secondary_action: () => muat(1),
        });
        const $w = d.fields_dict.daftar.$wrapper;

        function muat(ulang) {
            $w.html('<p class="text-muted">Memeriksa daftar folder...</p>');
            panggil("status_indeks", { perbarui: ulang }, "POST").then((s) => {
                const tunggu = s.diminta ? " Daftar baru sedang dibuat di latar belakang (beberapa menit)." : "";
                if (!s.dibuat) {
                    $w.html(`<p class="text-muted">Daftar folder belum ada.${tunggu} Klik <b>Cari</b> lagi nanti.</p>`);
                    return;
                }
                tampil(`<p class="text-muted">Daftar dibuat ${esc(s.dibuat)} WIB.${tunggu}</p>`);
            });
        }

        function tampil(info) {
            $w.html('<p class="text-muted">Memuat daftar folder... </p>');
            panggil("pilihan", { employee: frm.doc.name, cari: d.get_value("cari") || "", muat_ulang: 0 })
                .then((rows) => {
                    if (!rows || !rows.length) {
                        $w.html('<p class="text-muted">Tidak ada folder yang mirip. Coba cari dengan sebagian nama.</p>');
                        return;
                    }
                    $w.html(
                        info + rows
                            .map(
                                (r) =>
                                    `<div class="hd-calon" data-folder="${esc(r.folder)}" style="border-bottom:1px solid var(--border-color);padding:6px 0">` +
                                    `<div><b>${esc(r.folder)}</b> <span class="text-muted">${r.jumlah} berkas</span>` +
                                    (r.resign ? ' <span class="indicator-pill red">RESIGN</span>' : "") +
                                    ` <button type="button" class="btn btn-xs btn-default hd-lihat">Lihat isi</button>` +
                                    ` <button type="button" class="btn btn-xs btn-primary hd-sambung">Sambungkan</button></div>` +
                                    `<div class="hd-isi"></div></div>`
                            )
                            .join("")
                    );
                })
                .catch(() => $w.html('<p class="text-danger">Daftar folder gagal dimuat.</p>'));
        }
        $w.on("click", ".hd-lihat", function () {
            const $c = $(this).closest(".hd-calon");
            const folder = $c.attr("data-folder");
            panggil("isi", { folder: folder }).then((b) => $c.find(".hd-isi").html(tabel(folder, b || [], frm.doc.name)));
        });
        $w.on("click", ".hd-sambung", function () {
            const $c = $(this).closest(".hd-calon");
            panggil("sambungkan", { employee: frm.doc.name, folder: $c.attr("data-folder") }, "POST").then(() => {
                frappe.show_alert({ message: __("Folder disambungkan"), indicator: "green" });
                $c.remove();
                selesai();
            });
        });
        d.show();
        muat(0);
    }

    hris.dokumen.boleh = () => !!frappe.model.can_read("HRIS Employee Folder");

    hris.dokumen.isi = function (frm, $el) {
        const employee = frm.doc.name;
        const ulang = () => hris.dokumen.isi(frm, $el);
        $el.off(".hd").html('<span class="text-muted">Memuat dokumen...</span>');
        $el.on("click.hd", ".hd-pilih", () => pilih_folder(frm, ulang));
        $el.on("click.hd", ".hd-cek", function () {
            panggil("tandai_dicek", { sambungan: $(this).closest(".hd-blok").attr("data-name") }, "POST").then(ulang);
        });
        $el.on("click.hd", ".hd-lepas", function () {
            const nama = $(this).closest(".hd-blok").attr("data-name");
            frappe.confirm(__("Lepas folder ini dari karyawan? Berkas di file server tidak dihapus."), () =>
                panggil("lepas", { sambungan: nama }, "POST").then(ulang)
            );
        });
        $el.on("click.hd", ".hd-pindah", function () {
            const lama = $(this).closest(".hd-blok").attr("data-name");
            const folder = $(this).attr("data-folder");
            panggil("sambungkan", { employee: employee, folder: folder }, "POST")
                .then(() => panggil("lepas", { sambungan: lama }, "POST"))
                .then(ulang);
        });
        const tombol = '<p><button type="button" class="btn btn-sm btn-primary hd-pilih">Pilih Folder</button></p>';
        return panggil("data", { employee: employee }, "POST")
            .then((rows) => {
                if (frm.doc.name !== employee) {
                    return;
                }
                $el.html(
                    tombol +
                        (rows.length
                            ? rows.map((f) => blok(f, employee)).join("")
                            : '<p class="text-muted">Belum ada folder yang disambungkan.</p>')
                );
            })
            .catch(() => $el.html('<span class="text-danger">Dokumen tidak dapat dimuat. Periksa sambungan file server.</span>'));
    };

    // Tombol di toolbar, agar tetap bisa dipakai pada tampilan "Form lengkap".
    frappe.ui.form.on("HRIS Employee", {
        refresh(frm) {
            if (frm.is_new() || !hris.dokumen.boleh()) {
                return;
            }
            frm.add_custom_button(__("Dokumen"), () => {
                const d = new frappe.ui.Dialog({ title: __("Dokumen"), size: "large", fields: [{ fieldname: "isi", fieldtype: "HTML" }] });
                d.show();
                hris.dokumen.isi(frm, d.fields_dict.isi.$wrapper);
            });
        },
    });
})();
