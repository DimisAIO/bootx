Imports System.IO

Public Class Form1
    Private Sub Button1_Click(sender As Object, e As EventArgs) Handles Button1.Click
        If OpenFileDialog1.ShowDialog() = DialogResult.OK Then
            TextBox1.Text = Path.GetDirectoryName(OpenFileDialog1.FileName)
        End If
    End Sub

    Function Run(command As String, args As String) As Integer
        Dim Info As ProcessStartInfo = New ProcessStartInfo
        Info.FileName = Path.Combine(Environment.CurrentDirectory, "lib", command)
        Info.Arguments = args
        Info.CreateNoWindow = True
        Info.UseShellExecute = False
        Using p As Process = Process.Start(Info)
            p.WaitForExit()
            Return p.ExitCode
        End Using
    End Function

    Function Pwn() As Integer
        Dim Info As ProcessStartInfo = New ProcessStartInfo
        Info.FileName = Path.Combine(Environment.CurrentDirectory, "lib", "gaster")
        Info.Arguments = "pwn"
        Info.CreateNoWindow = True
        Info.UseShellExecute = False
        Using proc As Process = Process.Start(Info)
            Return proc.Id
        End Using
    End Function

    Function GetStatus() As Hashtable
        Dim Info As ProcessStartInfo = New ProcessStartInfo
        Info.FileName = Path.Combine(Environment.CurrentDirectory, "lib", "irecovery.exe")
        Info.Arguments = "-q"
        Info.CreateNoWindow = True
        Info.UseShellExecute = False
        Info.RedirectStandardOutput = True

        Dim p As Process = Process.Start(info)
        Dim output As String = p.StandardOutput.ReadToEnd()
        p.WaitForExit()

        Dim table As New Hashtable()

        For Each line As String In output.Split({Environment.NewLine}, StringSplitOptions.RemoveEmptyEntries)
            Dim parts = line.Split(New Char() {":"c}, 2)

            If parts.Length = 2 Then
                Dim key As String = parts(0).Trim()
                Dim value As String = parts(1).Trim()
                table(key) = value
            End If
        Next

        Return table
    End Function

    Function IsPwned(DFU As Hashtable) As Boolean
        Return DFU IsNot Nothing AndAlso DFU("ERROR") Is Nothing AndAlso DFU("PWND") IsNot Nothing
    End Function
    Private Sub Button2_Click(sender As Object, e As EventArgs) Handles Button2.Click
        Dim Files As String() = {"iBSS.img4", "iBEC.img4", "devicetree.img4", "kernelcache.img4"}
        For Each Image As String In Files
            If Not File.Exists(Path.Combine(TextBox1.Text, Image)) Then
                Label2.Text = Image & " is missing!"
                Return
            End If
        Next

        Dim DFU As Hashtable = GetStatus()

        If DFU("MODE") IsNot Nothing AndAlso DFU("MODE").ToString.Trim = "Recovery" Then
            Label2.Text = "Device is in recovery, please set to DFU!"
            Return
        End If

        If Not IsPwned(DFU) Then
            MsgBox("Please install the libusbK drivers with zadig" + Environment.NewLine + "Close gaster when the device reconnects!")

            Label2.Text = "Status: PWNing with Gaster"

            Dim current As Integer = Pwn()
            Dim pwned = False

            For x As Integer = 0 To 7
                DFU = GetStatus()
                If IsPwned(DFU) Then
                    pwned = True
                    Process.GetProcessById(current).Kill()
                    Exit For
                End If
            Next

            If Not pwned Then
                Label2.Text = "Status: Failed to run exploit"
                Return
            End If
        End If

        Dim CPID As String = DFU("CPID").ToString.Trim()
        Dim CPUS As String() = {"0x8010", "0x8015", "0x8011", "0x8012"}

        Label2.Text = "Status: Sending iBSS"
        Run("irecovery", $"-f {TextBox1.Text}\iBSS.img4")

        Label2.Text = "Status: Sending iBEC"
        Run("irecovery", $"-f {TextBox1.Text}\iBEC.img4")

        If CPUS.Contains(CPID) Then
            Run("irecovery", "-c go")
        End If

        Label2.Text = "Status: Sending Devicetree"
        Run("irecovery", $"-f {TextBox1.Text}\devicetree.img4")
        Run("irecovery", "-c devicetree")

        Label2.Text = "Status: Sending Trustcache"
        If File.Exists(Path.Combine(TextBox1.Text, "trustcache.img4")) Then
            Run("irecovery", $"-f {TextBox1.Text}\trustcache.img4")
            Run("irecovery", "-c firmware")
        End If

        Label2.Text = "Status: Sending Kernelcache"
        Run("irecovery", $"-f {TextBox1.Text}\kernelcache.img4")
        Run("irecovery", "-c bootx")

        Label2.Text = "Status: Hyperbole"
    End Sub

    Private Sub LinkLabel1_LinkClicked(sender As Object, e As LinkLabelLinkClickedEventArgs) Handles LinkLabel1.LinkClicked
        Process.Start("https://zadig.akeo.ie/")
    End Sub

    Private Sub LinkLabel2_LinkClicked(sender As Object, e As LinkLabelLinkClickedEventArgs) Handles LinkLabel2.LinkClicked
        MsgBox("Bootx by DimisAIO. This tool is free and open source." & Environment.NewLine & "The tool is inspired by Luke's Semaphorin boot script and uses binaries from libimobiledevice (irecovery) and vvaske (gaster) on github")
        MsgBox("The tool comes with absolutely no guarantee or support just like Semaphorin")
        MsgBox("It is recomended to use Mac/Linux if you have it! Windows should only be your last bet!")
    End Sub
End Class