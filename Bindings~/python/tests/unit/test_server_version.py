"""
    Copyright(C) 2026 Altom Consulting
"""

import pytest

from alttester.altdriver import AltDriver


@pytest.mark.parametrize("server_version, driver_version", [
    ("2.4.1", "2.4.1"),
    ("2.4.0", "2.4.3"),
    ("2.4.7", "2.4.0"),
    ("2.4.1-hotfix.1", "2.4.1"),
    ("1.3.0", "2.4.1"),
    ("1.0.0", "2.4.1"),
])
def test_supported_server_versions(server_version, driver_version):
    assert AltDriver._is_server_version_supported(server_version, driver_version)


@pytest.mark.parametrize("server_version, driver_version", [
    ("2.3.2", "2.4.1"),
    ("2.5.0", "2.4.1"),
    ("2.2.0", "2.4.1"),
    ("3.4.1", "2.4.1"),
    ("", "2.4.1"),
    ("unknown", "2.4.1"),
])
def test_unsupported_server_versions(server_version, driver_version):
    assert not AltDriver._is_server_version_supported(server_version, driver_version)
