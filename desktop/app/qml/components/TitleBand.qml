// SPDX-License-Identifier: GPL-3.0-or-later
// Additional permission: LICENSES/APP-STORE-EXCEPTION.md
import QtQuick
import QtQuick.Effects
import app.nectarlink

// Glass: the band the title bar is on. The page (`page`) scrolls under it, and
// shows through blurred. One even pane across the whole width, with a hairline
// under it. Where nothing can be blurred it's the page's own solid color.
Item {
    id: band
    required property Item page
    // How far past the band the picture goes, for the blur to have something
    // to take from at its lower edge.
    readonly property int reach: 32
    readonly property bool blurs: Theme.bandBlurs && visible && width > 0

    height: Theme.topBarHeight
    clip: true

    // On Linux the title bar is dragged by what isn't a control (NativeWindow):
    // what's under the band isn't one.
    property bool _nl_caption_cover: true

    // What's under it, first in the page's color: the blur alone would let the
    // sharp picture through.
    Rectangle {
        anchors.fill: parent
        color: Theme.surface
    }
    Loader {
        active: band.blurs
        width: band.width
        height: band.height + band.reach
        sourceComponent: Item {
            // Drawn again only when something in that part of the page changes.
            ShaderEffectSource {
                id: strip
                width: parent.width
                height: parent.height
                visible: false
                sourceItem: band.page
                sourceRect: Qt.rect(0, 0, width, height)
                // Half the pixels: it's blurred anyway.
                textureSize: Qt.size(Math.ceil(width / 2), Math.ceil(height / 2))
            }
            MultiEffect {
                anchors.fill: parent
                source: strip
                autoPaddingEnabled: false
                blurEnabled: true
                blurMax: 32
                blur: 1
                saturation: 0.35
            }
        }
    }
    Rectangle {
        anchors.fill: parent
        color: Theme.bandColor
        Behavior on color { enabled: !Theme.reduceMotion; ColorAnimation { duration: Theme.fadeNormal } }
    }
    Divider {
        anchors.left: parent.left
        anchors.right: parent.right
        anchors.bottom: parent.bottom
    }
    // The page's own controls under it take no pointer.
    MouseArea {
        anchors.fill: parent
        hoverEnabled: true
        onWheel: (wheel) => { wheel.accepted = false }
    }
}
