// SPDX-License-Identifier: GPL-3.0-or-later
// Additional permission: LICENSES/APP-STORE-EXCEPTION.md
package app.nectarlink.android.ui.kit

import androidx.compose.material3.ButtonDefaults
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.ui.res.stringResource
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.widthIn
import androidx.compose.material3.BasicAlertDialog
import androidx.compose.material3.ExperimentalMaterial3Api
import androidx.compose.material3.LocalContentColor
import androidx.compose.material3.ProvideTextStyle
import androidx.compose.material3.Surface
import androidx.compose.runtime.CompositionLocalProvider
import androidx.compose.runtime.compositionLocalOf
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.layout.Layout
import androidx.compose.ui.semantics.heading
import androidx.compose.ui.semantics.semantics
import androidx.compose.ui.unit.Constraints
import androidx.compose.ui.unit.dp
import androidx.compose.ui.window.DialogProperties
import app.nectarlink.android.ui.theme.LocalGlassTheme
import app.nectarlink.android.R
import app.nectarlink.android.ui.theme.glassModalContainerColor
import androidx.compose.material3.AlertDialog as MaterialAlertDialog

/**
 * A question before something: what happens, the word for it, and Cancel. With [destructive] (it
 * deletes, and can't be undone) the word is in the error colour.
 */
@Composable
fun ConfirmDialog(
    title: String,
    text: String,
    confirm: String,
    onConfirm: () -> Unit,
    onDismiss: () -> Unit,
    destructive: Boolean = false,
) {
    val word = if (destructive) MaterialTheme.colorScheme.error else MaterialTheme.colorScheme.primary
    AlertDialog(
        onDismissRequest = onDismiss,
        containerColor = glassModalContainerColor(),
        title = { Text(title) },
        text = { Text(text) },
        confirmButton = {
            TextButton(onClick = onConfirm, colors = ButtonDefaults.textButtonColors(contentColor = word)) { Text(confirm) }
        },
        dismissButton = { TextButton(onClick = onDismiss) { Text(stringResource(R.string.action_cancel)) } },
    )
}

/** Which of a question's words a button is, or null outside one. */
internal enum class DialogWord { CONFIRM, DISMISS }

internal val LocalDialogWord = compositionLocalOf<DialogWord?> { null }

/**
 * A question or a small form over the page, taken by Material's own name. Glass's is narrow, its
 * words are capsules as wide as each other, and the one that goes on has the accent
 * ([TextButton] sees to that).
 */
@OptIn(ExperimentalMaterial3Api::class)
@Composable
fun AlertDialog(
    onDismissRequest: () -> Unit,
    confirmButton: @Composable () -> Unit,
    modifier: Modifier = Modifier,
    dismissButton: (@Composable () -> Unit)? = null,
    icon: (@Composable () -> Unit)? = null,
    title: (@Composable () -> Unit)? = null,
    text: (@Composable () -> Unit)? = null,
    containerColor: Color = glassModalContainerColor(),
    properties: DialogProperties = DialogProperties(),
) {
    if (!LocalGlassTheme.current) {
        MaterialAlertDialog(
            onDismissRequest = onDismissRequest,
            confirmButton = confirmButton,
            modifier = modifier,
            dismissButton = dismissButton,
            icon = icon,
            title = title,
            text = text,
            containerColor = containerColor,
            properties = properties,
        )
        return
    }
    val scheme = MaterialTheme.colorScheme
    BasicAlertDialog(onDismissRequest = onDismissRequest, modifier = modifier.widthIn(min = 280.dp, max = 340.dp), properties = properties) {
        Surface(shape = MaterialTheme.shapes.extraLarge, color = containerColor, contentColor = scheme.onSurface) {
            Column(Modifier.padding(start = 14.dp, end = 14.dp, top = 22.dp, bottom = 14.dp)) {
                Column(
                    Modifier.weight(1f, fill = false).padding(horizontal = 8.dp),
                    verticalArrangement = Arrangement.spacedBy(8.dp),
                ) {
                    icon?.invoke()
                    if (title != null) {
                        ProvideTextStyle(MaterialTheme.typography.titleMedium) { Box(Modifier.semantics { heading() }) { title() } }
                    }
                    if (text != null) {
                        CompositionLocalProvider(LocalContentColor provides scheme.onSurfaceVariant) {
                            ProvideTextStyle(MaterialTheme.typography.bodyMedium) { Box(Modifier.weight(1f, fill = false)) { text() } }
                        }
                    }
                }
                Spacer(Modifier.height(20.dp))
                DialogWords(confirmButton, dismissButton)
            }
        }
    }
}

/** A question's words: side by side and as wide as each other, or under each other where one doesn't fit so. */
@Composable
private fun DialogWords(confirm: @Composable () -> Unit, dismiss: (@Composable () -> Unit)?) {
    Layout(
        content = {
            if (dismiss != null) {
                CompositionLocalProvider(LocalDialogWord provides DialogWord.DISMISS) { Box(propagateMinConstraints = true) { dismiss() } }
            }
            CompositionLocalProvider(LocalDialogWord provides DialogWord.CONFIRM) { Box(propagateMinConstraints = true) { confirm() } }
        },
        modifier = Modifier.fillMaxWidth(),
    ) { words, constraints ->
        val gap = 8.dp.roundToPx()
        val width = constraints.maxWidth
        val half = (width - gap) / 2
        val beside = words.size == 2 && words.all { it.maxIntrinsicWidth(Constraints.Infinity) <= half }
        val each = if (beside) half else width
        val placed = words.map { it.measure(Constraints(minWidth = each, maxWidth = each)) }
        if (beside) {
            layout(width, placed.maxOf { it.height }) {
                placed.forEachIndexed { i, word -> word.placeRelative(i * (half + gap), 0) }
            }
        } else {
            layout(width, placed.sumOf { it.height } + gap * (placed.size - 1)) {
                // The one that goes on comes first.
                var y = 0
                placed.reversed().forEach { word ->
                    word.placeRelative(0, y)
                    y += word.height + gap
                }
            }
        }
    }
}
