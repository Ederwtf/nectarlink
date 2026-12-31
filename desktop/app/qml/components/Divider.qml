// SPDX-License-Identifier: GPL-3.0-or-later
// Additional permission: LICENSES/APP-STORE-EXCEPTION.md
import QtQuick
import app.nectarlink

// A hairline separator.
Rectangle {
    // For ListRow, which draws its own where there is none.
    readonly property bool isDivider: true
    implicitWidth: 1
    implicitHeight: 1
    color: Theme.outlineVariant
}
