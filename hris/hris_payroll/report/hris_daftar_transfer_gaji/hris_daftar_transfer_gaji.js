frappe.query_reports["HRIS Daftar Transfer Gaji"] = {
    filters: [
        { fieldname: "payroll_period", label: __("Periode Gaji"), fieldtype: "Link",
          options: "HRIS Payroll Period", reqd: 1,
          get_query: () => ({ filters: { status: "Final" } }) },
    ],
};
