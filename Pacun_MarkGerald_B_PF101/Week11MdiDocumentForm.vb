''' <summary>
''' One document window. This form is used as an MDI CHILD: the parent sets   doc.MdiParent = Me   before showing it.
''' Every instance owns its own RichTextBox, so typing in one document never changes another.
''' </summary>
Public Class Week11MdiDocumentForm
    Inherits Form

    Private ReadOnly documentNumber As Integer
    Private editor As RichTextBox
    Private countLabel As Label

    Public Sub New(number As Integer)
        documentNumber = number

        Me.Text = "Document " & number.ToString()
        Me.Size = New Size(440, 320)
        Me.MinimumSize = New Size(240, 160)
        Me.BackColor = Color.White

        BuildLayout()

        AddHandler Me.Shown, Sub(s, ev)
                                 editor.SelectionStart = editor.TextLength
                                 editor.Focus()
                             End Sub
    End Sub

    Private Sub BuildLayout()
        ' Writing area (white page with a little breathing room)
        Dim editorHost As New Panel() With {
            .Dock = DockStyle.Fill,
            .Padding = New Padding(10),
            .BackColor = Color.White
        }
        editor = New RichTextBox() With {
            .Dock = DockStyle.Fill,
            .BorderStyle = BorderStyle.None,
            .Font = New Font("Segoe UI", 10.0F),
            .AcceptsTab = True,
            .DetectUrls = False,
            .BackColor = Color.White,
            .Text = "This is Document " & documentNumber.ToString() & "." & vbCrLf &
                    "Type here. Each document window keeps its own separate text."
        }
        AddHandler editor.TextChanged, AddressOf Editor_TextChanged
        editorHost.Controls.Add(editor)
        Me.Controls.Add(editorHost)

        ' Header strip: document name on the left, character count on the right
        Dim header As New Panel() With {
            .Dock = DockStyle.Top,
            .Height = 30,
            .BackColor = Color.FromArgb(238, 238, 242)
        }
        header.Controls.Add(New Label() With {
            .Text = "Document " & documentNumber.ToString() & "  " & ChrW(8212) & "  MDI child window",
            .Dock = DockStyle.Fill,
            .Font = New Font("Segoe UI", 8.5F, FontStyle.Bold),
            .ForeColor = Color.FromArgb(60, 60, 70),
            .TextAlign = ContentAlignment.MiddleLeft,
            .Padding = New Padding(10, 0, 0, 0)
        })
        countLabel = New Label() With {
            .Dock = DockStyle.Right,
            .AutoSize = False,
            .Width = 110,
            .Font = New Font("Segoe UI", 8.0F),
            .ForeColor = Color.Gray,
            .TextAlign = ContentAlignment.MiddleRight,
            .Padding = New Padding(0, 0, 10, 0)
        }
        header.Controls.Add(countLabel)
        Me.Controls.Add(header)

        ' Purple accent strip on top, so a child window is easy to tell apart from the dark parent area
        Me.Controls.Add(New Panel() With {
            .Dock = DockStyle.Top,
            .Height = 3,
            .BackColor = Color.FromArgb(138, 100, 255)
        })

        Editor_TextChanged(Nothing, EventArgs.Empty)
    End Sub

    Private Sub Editor_TextChanged(sender As Object, e As EventArgs)
        countLabel.Text = editor.TextLength.ToString() & " characters"
    End Sub

End Class