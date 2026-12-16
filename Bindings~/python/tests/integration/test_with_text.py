"""
    Copyright(C) 2026 Altom Consulting
"""

import pytest

from .utils import Scenes
from alttester import By
from alttester.altdriver import AltDriver


class TestWithText:

    @pytest.fixture(autouse=True)
    def setup(self, alt_driver):
        self.alt_driver = alt_driver
        self.alt_driver.find_object(
            By.PATH, "/AltTesterPrefab//CloseButton", enabled=False).tap()
        self.alt_driver.reset_input()
        self.alt_driver.load_scene(Scenes.Scene01)

    def test_get_all_elements_with_text(self):
        alt_objects = self.alt_driver.get_all_elements(with_text=True)

        assert AltDriver.rows_carry_text(alt_objects)
        assert all(alt_object.text_sent for alt_object in alt_objects)

        by_name = {alt_object.name: alt_object for alt_object in alt_objects}
        capsule_info = self.alt_driver.find_object(By.NAME, "CapsuleInfo")
        assert by_name["CapsuleInfo"].text == capsule_info.get_text()
        assert by_name["Capsule"].text is None

    def test_get_all_elements_without_text_is_unchanged(self):
        alt_objects = self.alt_driver.get_all_elements()

        assert not AltDriver.rows_carry_text(alt_objects)
        assert all(alt_object.text is None for alt_object in alt_objects)

    def test_find_objects_with_text(self):
        alt_objects = self.alt_driver.find_objects(By.NAME, "CapsuleInfo", with_text=True)

        assert len(alt_objects) == 1
        assert alt_objects[0].text == alt_objects[0].get_text()

    def test_find_objects_which_contain_with_text(self):
        alt_objects = self.alt_driver.find_objects_which_contain(By.NAME, "Capsule", with_text=True)

        texts = {alt_object.name: alt_object.text for alt_object in alt_objects}
        assert texts["Capsule"] is None
        assert texts["CapsuleInfo"] == self.alt_driver.find_object(By.NAME, "CapsuleInfo").get_text()
