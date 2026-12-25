frappe.query_reports["HRIS Rincian Telat dan Lembur"] = {
    filters: [
        { fieldname: "from_date", label: __("Dari Tanggal"), fieldtype: "Date", reqd: 1,
          default: frappe.datetime.add_days(frappe.datetime.get_today(), -30) },
        { fieldname: "to_date", label: __("Sampai Tanggal"), fieldtype: "Date", reqd: 1,
          default: frappe.datetime.add_days(frappe.datetime.get_today(), -1) },
        { fieldname: "jenis", label: __("Jenis"), fieldtype: "Select",
          options: ["Semua", "Telat", "Pulang Cepat", "Lembur"], default: "Semua" },
        { fieldname: "company", label: __("Company"), fieldtype: "Link", options: "Company" },
        { fieldname: "department", label: __("Department"), fieldtype: "Link", options: "HRIS Department" },
        { fieldname: "employee", label: __("Karyawan"), fieldtype: "Link", options: "Employee" },
    ],
};
