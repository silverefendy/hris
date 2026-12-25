frappe.query_reports["HRIS Saldo Cuti"] = {
    filters: [
        { fieldname: "year", label: __("Tahun"), fieldtype: "Int", reqd: 1, default: new Date().getFullYear() },
        { fieldname: "company", label: __("Company"), fieldtype: "Link", options: "Company" },
        { fieldname: "department", label: __("Department"), fieldtype: "Link", options: "HRIS Department" },
        { fieldname: "employee", label: __("Karyawan"), fieldtype: "Link", options: "HRIS Employee" },
    ],
};
