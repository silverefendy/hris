app_name = "hris"
app_title = "HRIS CML"
app_publisher = "Efendy"
app_description = "HRIS CML"
app_email = "silver.efendy@gmail.com"
app_license = "mit"

# Apps
# ------------------

# required_apps = []

# Each item in the list will be shown as an app in the apps page
# add_to_apps_screen = [
# 	{
# 		"name": "hris",
# 		"logo": "/assets/hris/logo.png",
# 		"title": "HRIS CML",
# 		"route": "/hris",
# 		"has_permission": "hris.api.permission.has_app_permission"
# 	}
# ]

# Includes in <head>
# ------------------

# include js, css files in header of desk.html
# app_include_css = "/assets/hris/css/hris.css"
# app_include_js = "/assets/hris/js/hris.js"

# include js, css files in header of web template
# web_include_css = "/assets/hris/css/hris.css"
# web_include_js = "/assets/hris/js/hris.js"

# include custom scss in every website theme (without file extension ".scss")
# website_theme_scss = "hris/public/scss/website"

# include js, css files in header of web form
# webform_include_js = {"doctype": "public/js/doctype.js"}
# webform_include_css = {"doctype": "public/css/doctype.css"}

# include js in page
# page_js = {"page" : "public/js/file.js"}

# include js in doctype views
# doctype_js = {"doctype" : "public/js/doctype.js"}
# doctype_list_js = {"doctype" : "public/js/doctype_list.js"}
# doctype_tree_js = {"doctype" : "public/js/doctype_tree.js"}
# doctype_calendar_js = {"doctype" : "public/js/doctype_calendar.js"}

# Svg Icons
# ------------------
# include app icons in desk
# app_include_icons = "hris/public/icons.svg"

# Home Pages
# ----------

# application home page (will override Website Settings)
# home_page = "login"

# website user home page (by Role)
# role_home_page = {
# 	"Role": "home_page"
# }

# Generators
# ----------

# automatically create page for each record of this doctype
# website_generators = ["Web Page"]

# automatically load and sync documents of this doctype from downstream apps
# importable_doctypes = [doctype_1]

# Jinja
# ----------

# add methods and filters to jinja environment
# jinja = {
# 	"methods": "hris.utils.jinja_methods",
# 	"filters": "hris.utils.jinja_filters"
# }

# Installation
# ------------

# before_install = "hris.install.before_install"
# after_install = "hris.install.after_install"

# Uninstallation
# ------------

# before_uninstall = "hris.uninstall.before_uninstall"
# after_uninstall = "hris.uninstall.after_uninstall"

# Integration Setup
# ------------------
# To set up dependencies/integrations with other apps
# Name of the app being installed is passed as an argument

# before_app_install = "hris.utils.before_app_install"
# after_app_install = "hris.utils.after_app_install"

# Integration Cleanup
# -------------------
# To clean up dependencies/integrations with other apps
# Name of the app being uninstalled is passed as an argument

# before_app_uninstall = "hris.utils.before_app_uninstall"
# after_app_uninstall = "hris.utils.after_app_uninstall"

# Build
# ------------------
# To hook into the build process

# after_build = "hris.build.after_build"

# Desk Notifications
# ------------------
# See frappe.core.notifications.get_notification_config

# notification_config = "hris.notifications.get_notification_config"

# Awesome Bar
# -----------
# Extra search results: list of dicts with label, description, route, index.
# route: ["List", "ToDo"], "/desk/docs/some/page", or "https://example.com"
# awesomebar_search = ["hris.search.awesomebar_results"]

# Permissions
# -----------
# Permissions evaluated in scripted ways

# permission_query_conditions = {
# 	"Event": "frappe.desk.doctype.event.event.get_permission_query_conditions",
# }
#
# has_permission = {
# 	"Event": "frappe.desk.doctype.event.event.has_permission",
# }

# Document Events
# ---------------
# Hook on document methods and events

# doc_events = {
# 	"*": {
# 		"on_update": "method",
# 		"on_cancel": "method",
# 		"on_trash": "method"
# 	}
# }

# Scheduled Tasks
# ---------------

# scheduler_events = {
# 	"all": [
# 		"hris.tasks.all"
# 	],
# 	"daily": [
# 		"hris.tasks.daily"
# 	],
# 	"hourly": [
# 		"hris.tasks.hourly"
# 	],
# 	"weekly": [
# 		"hris.tasks.weekly"
# 	],
# 	"monthly": [
# 		"hris.tasks.monthly"
# 	],
# }

# Testing
# -------

# before_tests = "hris.install.before_tests"

# Extend DocType Class
# ------------------------------
#
# Specify custom mixins to extend the standard doctype controller.
# extend_doctype_class = {
# 	"Task": "hris.custom.task.CustomTaskMixin"
# }

# Overriding Methods
# ------------------------------
#
# override_whitelisted_methods = {
# 	"frappe.desk.doctype.event.event.get_events": "hris.event.get_events"
# }
#
# each overriding function accepts a `data` argument;
# generated from the base implementation of the doctype dashboard,
# along with any modifications made in other Frappe apps
# override_doctype_dashboards = {
# 	"Task": "hris.task.get_dashboard_data"
# }

# exempt linked doctypes from being automatically cancelled
#
# auto_cancel_exempted_doctypes = ["Auto Repeat"]

# Ignore links to specified DocTypes when deleting documents
# -----------------------------------------------------------

# ignore_links_on_delete = ["Communication", "ToDo"]

# Request Events
# ----------------
# before_request = ["hris.utils.before_request"]
# after_request = ["hris.utils.after_request"]

# Job Events
# ----------
# before_job = ["hris.utils.before_job"]
# after_job = ["hris.utils.after_job"]

# User Data Protection
# --------------------

# user_data_fields = [
# 	{
# 		"doctype": "{doctype_1}",
# 		"filter_by": "{filter_by}",
# 		"redact_fields": ["{field_1}", "{field_2}"],
# 		"partial": 1,
# 	},
# 	{
# 		"doctype": "{doctype_2}",
# 		"filter_by": "{filter_by}",
# 		"partial": 1,
# 	},
# 	{
# 		"doctype": "{doctype_3}",
# 		"strict": False,
# 	},
# 	{
# 		"doctype": "{doctype_4}"
# 	}
# ]

# Authentication and authorization
# --------------------------------

# auth_hooks = [
# 	"hris.auth.validate"
# ]

# Automatically update python controller files with type annotations for this app.
# export_python_type_annotations = True

# default_log_clearing_doctypes = {
# 	"Logging DocType Name": 30  # days to retain logs
# }

# Translation
# ------------
# List of apps whose translatable strings should be excluded from this app's translations.
# ignore_translatable_strings_from = []


# --- HRIS: dependensi dan setup ---
required_apps = ["frappe", "erpnext"]

after_install = "hris.setup.install.after_install"
after_migrate = [
    "hris.setup.install.after_migrate",
    "hris.setup.izin.after_migrate",
]

doc_events = {
	"HRIS Working Hour": {
		"before_validate": ["hris.hris_attendance.services.leave_request.isi_dari_cuti", "hris.hris_attendance.services.lembur_libur.catat"],
	},
	"HRIS Shift Assignment": {
	    "on_update": "hris.hris_attendance.services.department_aturan.setelah_simpan_penugasan",
	    "after_delete": "hris.hris_attendance.services.department_aturan.setelah_hapus_penugasan",
	},
	"Employee": {
		"validate": "hris.hris_attendance.services.employee_group.validate_employee_group",
	},
}

app_include_js = [
    "/assets/hris/js/hris_audit_trail.js",
    "/assets/hris/js/hris_sync_status.js",
    "/assets/hris/js/hris_device_actions.js",
    "/assets/hris/js/hris_dokumen.js",
    "/assets/hris/js/hris_cek_data.js",
    "/assets/hris/js/hris_employee_card.js",
    "/assets/hris/js/hris_list_id.js",
]

app_include_css = ["/assets/hris/css/hris_employee_card.css"]

add_to_apps_screen = [
	{
		"name": "hris",
		"logo": "/assets/hris/images/hris-logo.svg",
		"title": "HRIS",
		"route": "/desk/hris-attendance/hris",
	}
]


# K-127: pembatasan baris HRIS Employee Pay (Payroll Admin hanya melihat gaji Harian)
permission_query_conditions = {
    "HRIS Employee Pay": "hris.hris_payroll.doctype.hris_employee_pay.hris_employee_pay.get_permission_query_conditions",
    "HRIS Payroll Slip": "hris.hris_payroll.doctype.hris_payroll_slip.hris_payroll_slip.get_permission_query_conditions",
    "HRIS Employee Component": "hris.hris_payroll.doctype.hris_employee_component.hris_employee_component.get_permission_query_conditions",
}
has_permission = {
    "HRIS Employee Pay": "hris.hris_payroll.doctype.hris_employee_pay.hris_employee_pay.has_permission",
    "HRIS Payroll Slip": "hris.hris_payroll.doctype.hris_payroll_slip.hris_payroll_slip.has_permission",
    "HRIS Employee Component": "hris.hris_payroll.doctype.hris_employee_component.hris_employee_component.has_permission",
}
