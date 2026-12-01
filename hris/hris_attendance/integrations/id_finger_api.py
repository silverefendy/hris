"""Endpoint nomor ID Finger berikutnya untuk Device Tool.

Autentikasi: header X-HRIS-Token (sama dengan endpoint agen). Tidak menulis apa pun dan
tidak memesan nomor. Respons memuat nama site supaya tujuan salah mudah terlihat.
"""
import frappe

from hris.hris_attendance.services.agent_auth import verify_agent_request
from hris.hris_employee_data.services.id_finger import hitung_id_berikutnya


@frappe.whitelist(allow_guest=True, methods=["POST"])
def get_id_finger_berikutnya():
    verify_agent_request()
    hasil = hitung_id_berikutnya()
    hasil["site"] = frappe.local.site
    return hasil
