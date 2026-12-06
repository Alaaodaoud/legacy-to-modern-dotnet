Attribute VB_Name = "modInventory"
' Illustrative legacy code. See legacy/README.md.
Option Explicit

' PROBLEM 13: global mutable state shared by every form.
Public gConn As ADODB.Connection
Public gLastError As String

Public Function UsePart(ByVal orderId As Long, ByVal sku As String, ByVal qty As Long) As Boolean
    ' PROBLEM 14: blanket error suppression. Failures look like success.
    On Error Resume Next

    Dim rs As New ADODB.Recordset
    Dim price As Double          ' PROBLEM 7 again: floating-point money

    rs.Open "SELECT * FROM Parts WHERE Sku = '" & sku & "'", gConn   ' PROBLEM 6 again: SQL injection

    If rs.EOF Then
        gLastError = "No such part"
        UsePart = False
        Exit Function
    End If

    If rs("Stock") >= qty Then
        gConn.Execute "UPDATE Parts SET Stock = Stock - " & qty & " WHERE Sku = '" & sku & "'"
        gConn.Execute "INSERT INTO OrderLines (OrderId, Sku, Qty) VALUES (" & orderId & ",'" & sku & "'," & qty & ")"
        UsePart = True
    End If
End Function
