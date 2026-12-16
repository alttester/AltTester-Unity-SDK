"""
    Copyright(C) 2026 Altom Consulting
"""

import pytest

from alttester.exceptions import InvalidParameterTypeException
from alttester.commands import CallMethod, GetApplicationScreenSize


class TestCallMethod:

    @pytest.fixture(autouse=True)
    def setup(self):
        self.connection = None

    def test_constructor(self):
        command = CallMethod(
            self.connection,
            'AltScript',
            'methodName',
            assembly='assemblyName',
            parameters=[1, 'string_param', 0.5, [1, 2, 3]],
            type_of_parameters=['System.String'],
        )

        assert command.component_name == 'AltScript'
        assert command.method_name == 'methodName'
        assert command.parameters == [
            '1', '"string_param"', '0.5', '[1, 2, 3]']
        assert command.type_of_parameters == ['System.String']
        assert command.assembly == 'assemblyName'

    def test_with_invalid_type_of_parameters(self):
        with pytest.raises(InvalidParameterTypeException):
            CallMethod(
                self.connection,
                'AltScript',
                'methodName',
                parameters=[1, 'stringparam', 0.5, [1, 2, 3]],
                type_of_parameters='System.String'
            )

    def test_with_invalid_parameters(self):
        with pytest.raises(InvalidParameterTypeException):
            CallMethod(
                self.connection,
                "AltScript",
                "methodName",
                parameters="1?stringparam?0.5?[1,2,3]",
                type_of_parameters=["System.String"]
            )


class FakeConnection:
    """Records what a command sends and answers with a canned response."""

    def __init__(self, response):
        self.response = response
        self.sent = []

    def send(self, data):
        self.sent.append(data)

    def recv(self):
        return self.response


class TestGetApplicationScreenSize:

    def test_sends_the_dedicated_command(self):
        connection = FakeConnection({"data": '{"x": 1280.0, "y": 720.0}'})

        GetApplicationScreenSize.run(connection)

        assert len(connection.sent) == 1
        assert connection.sent[0]["commandName"] == "getApplicationScreenSize"

    @pytest.mark.parametrize("data", [
        '{"x": 1280, "y": 720}',  # Unity answers with integers
        '{"x": 1280.0, "y": 720.0}',  # Unreal answers with floats
    ])
    def test_returns_width_and_height_as_ints(self, data):
        connection = FakeConnection({"data": data})

        width, height = GetApplicationScreenSize.run(connection)

        assert (width, height) == (1280, 720)
        assert isinstance(width, int) and isinstance(height, int)
