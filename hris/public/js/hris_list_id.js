// List view HRIS: kolom pertama selalu ID, judul (title_field) pindah ke kolom kedua.
// Hanya untuk DocType berawalan "HRIS ". Hanya tampilan, data tidak berubah.
(() => {
    const proto = frappe.views?.ListView?.prototype;
    if (!proto || proto.hris_id_di_depan) return;
    proto.hris_id_di_depan = true;

    const asli = proto.setup_columns;
    proto.setup_columns = async function (...args) {
        await asli.apply(this, args);

        if (!this.doctype.startsWith("HRIS ")) return;
        const judul = this.meta.title_field;
        if (!judul || judul === "name") return; // sudah ID di depan

        // buang kolom ID yang ditaruh Frappe di belakang
        const kolom = this.columns.filter((c) => c.df?.fieldname !== "name");
        const subjek = kolom.findIndex((c) => c.type === "Subject");
        if (subjek >= 0) {
            const [lama] = kolom.splice(subjek, 1);
            // kalau ID memang sama dengan judul (autoname field:...), jangan tampil dua kali
            if (this.meta.autoname !== `field:${judul}`) {
                kolom.unshift({ ...lama, type: "Field" });
            }
        }
        kolom.unshift({ type: "Subject", df: { label: __("ID"), fieldname: "name" } });
        this.columns = kolom;
    };
})();
