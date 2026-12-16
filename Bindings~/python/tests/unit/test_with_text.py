"""
    Copyright(C) 2026 Altom Consulting
"""

import json

import pytest

from alttester.altdriver import AltDriver
from alttester.altobject import AltObject
from alttester.by import By
from alttester.commands import FindObjects, FindObjectsWhichContain
from alttester.exceptions import CommandResponseTimeoutException


class ScriptedConnection:
    """Records what the driver sends and answers each command with the next canned response."""

    def __init__(self, *responses):
        self.responses = list(responses)
        self.sent = []

    def send(self, data):
        self.sent.append(data)

    def recv(self):
        response = self.responses.pop(0)
        if isinstance(response, Exception):
            raise response
        return response

    def get_implicit_timeout(self):
        return -1


def reply(rows):
    return {"data": json.dumps(rows)}


def row(name, object_id, **extra):
    data = {"name": name, "id": object_id, "type": "", "enabled": True}
    data.update(extra)
    return data


def driver_with(connection):
    driver = AltDriver.__new__(AltDriver)
    driver._connection = connection
    return driver


ROWS_WITH_TEXT = [
    row("Settings", 1, text="Settings"),
    row("Empty", 2, text=""),
    row("Cube", 3, text=None),
]

ROWS_FROM_OLD_SDK = [row("Settings", 1), row("Cube", 3)]


class TestRequest:

    @pytest.mark.parametrize("command", [FindObjects, FindObjectsWhichContain])
    def test_without_with_text_nothing_is_added(self, command):
        connection = ScriptedConnection(reply([]))

        command.run(connection, By.NAME, "Cube", By.NAME, "", True)

        assert "withText" not in connection.sent[0]
        assert connection.sent[0]["commandName"] == "findObjects"

    @pytest.mark.parametrize("command", [FindObjects, FindObjectsWhichContain])
    def test_with_text_false_adds_nothing(self, command):
        connection = ScriptedConnection(reply([]))

        command.run(connection, By.NAME, "Cube", By.NAME, "", True, False)

        assert "withText" not in connection.sent[0]

    @pytest.mark.parametrize("command", [FindObjects, FindObjectsWhichContain])
    def test_with_text_true_is_sent(self, command):
        connection = ScriptedConnection(reply([]))

        command.run(connection, By.NAME, "Cube", By.NAME, "", True, True)

        assert connection.sent[0]["withText"] is True

    def test_get_all_elements_sends_with_text(self):
        connection = ScriptedConnection(reply(ROWS_WITH_TEXT))

        driver_with(connection).get_all_elements(with_text=True)

        assert connection.sent[0]["path"] == "//*"
        assert connection.sent[0]["withText"] is True

    def test_get_all_elements_without_with_text_sends_nothing_new(self):
        connection = ScriptedConnection(reply(ROWS_WITH_TEXT))

        driver_with(connection).get_all_elements()

        assert "withText" not in connection.sent[0]


class TestAltObjectText:

    @pytest.mark.parametrize("data, text, sent", [
        (row("a", 1, text="x"), "x", True),
        (row("a", 1, text=""), "", True),
        (row("a", 1, text=None), None, True),
        (row("a", 1), None, False),
    ])
    def test_text_and_text_sent(self, data, text, sent):
        alt_object = AltObject(None, data)

        assert alt_object.text == text
        assert alt_object.text_sent is sent

    def test_text_is_not_sent_back_to_the_sdk(self):
        alt_object = AltObject(None, row("a", 1, text="x"))

        assert "text" not in alt_object.to_json()

    @pytest.mark.parametrize("rows, expected", [
        (ROWS_WITH_TEXT, True),
        ([row("a", 1, text=None)], True),
        (ROWS_FROM_OLD_SDK, False),
        ([], False),
        (None, False),
    ])
    def test_rows_carry_text(self, rows, expected):
        alt_objects = None if rows is None else [AltObject(None, data) for data in rows]

        assert AltDriver.rows_carry_text(alt_objects) is expected


class TestReadingTexts:

    @pytest.mark.parametrize("method", ["find_objects", "find_objects_which_contain"])
    def test_texts_come_from_the_rows(self, method):
        connection = ScriptedConnection(reply(ROWS_WITH_TEXT))

        alt_objects = getattr(driver_with(connection), method)(By.NAME, "x", with_text=True)

        assert [o.text for o in alt_objects] == ["Settings", "", None]
        assert len(connection.sent) == 1  # no getText calls

    def test_old_sdk_falls_back_to_get_text(self):
        connection = ScriptedConnection(
            reply(ROWS_FROM_OLD_SDK),
            {"data": json.dumps("Settings")},
            {"error": {"type": "propertyNotFound", "message": "No valid text property", "trace": ""}},
        )

        alt_objects = driver_with(connection).find_objects(By.NAME, "x", with_text=True)

        assert [o.text for o in alt_objects] == ["Settings", None]
        assert not AltDriver.rows_carry_text(alt_objects)  # tells that the SDK sent no texts
        assert [m["commandName"] for m in connection.sent] == ["findObjects", "getText", "getText"]

    def test_fallback_does_not_hide_a_timeout(self):
        connection = ScriptedConnection(
            reply(ROWS_FROM_OLD_SDK),
            CommandResponseTimeoutException(),
        )

        with pytest.raises(CommandResponseTimeoutException):
            driver_with(connection).find_objects(By.NAME, "x", with_text=True)

    def test_without_with_text_there_is_no_fallback(self):
        connection = ScriptedConnection(reply(ROWS_FROM_OLD_SDK))

        alt_objects = driver_with(connection).find_objects(By.NAME, "x")

        assert [o.text_sent for o in alt_objects] == [False, False]
        assert len(connection.sent) == 1

    def test_no_objects_means_no_fallback(self):
        connection = ScriptedConnection(reply([]))

        assert driver_with(connection).find_objects(By.NAME, "x", with_text=True) == []
        assert len(connection.sent) == 1
