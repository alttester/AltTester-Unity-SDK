"""
    Copyright(C) 2026 Altom Consulting
"""

from alttester.commands.base_command import BaseCommand


class GetApplicationScreenSize(BaseCommand):
    """Asks the instrumented application for its screen size.

    The SDK answers with the size it renders at (``Screen.width``/``Screen.height`` in Unity, the game
    viewport size in Unreal), so the command works on every engine the driver supports.
    """

    def __init__(self, connection):
        super().__init__(connection, "getApplicationScreenSize")

    def execute(self):
        data = self.send()
        return (int(data["x"]), int(data["y"]))
