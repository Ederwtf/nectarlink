// SPDX-License-Identifier: GPL-3.0-or-later
// Additional permission: LICENSES/APP-STORE-EXCEPTION.md
import QtQuick
import app.nectarlink

// The edge of a pane of glass: a lit line just inside it, and a dark one just
// outside that sets it off from a light page. Fill the pane with it.
// Only for what floats over the content (a sheet, a menu, a notice): cards,
// rows and buttons are opaque, and stand out by their fill. No sheen is
// painted on, which would take contrast from the text under it.
// It draws only in Glass; in the other themes the loader stays empty. In Glass
// it's built the first time it shows, and kept.
Loader {
    id: rim
    property real radius: Theme.radiusLg
    // Off where something else already draws a line round the pane.
    property bool elevated: true
    property bool shownOnce: false

    anchors.fill: parent
    visible: Theme.glass && width > 0 && height > 0
    onVisibleChanged: if (visible) shownOnce = true
    Component.onCompleted: if (visible) shownOnce = true
    active: Theme.glass && shownOnce
    sourceComponent: Item {
        Rectangle {
            visible: rim.elevated
            anchors.fill: parent
            anchors.margins: -1
            radius: rim.radius + 1
            color: "transparent"
            border.width: 1
            border.color: Theme.glassLine
        }
        Rectangle {
            anchors.fill: parent
            radius: rim.radius
            color: "transparent"
            border.width: 1
            border.color: Theme.glassEdge
        }
    }
}
