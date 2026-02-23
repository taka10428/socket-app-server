Imports System.Net
Imports System.Net.Sockets
Imports System.Text

Module Module1

    Private cts As New Threading.CancellationTokenSource()

    Sub Main()

        Dim ipEndPoint As New IPEndPoint(IPAddress.Loopback, 9000)

        Dim listener As New Socket(ipEndPoint.AddressFamily, SocketType.Stream, ProtocolType.Tcp)
        listener.Bind(ipEndPoint)
        listener.Listen(1)
        Console.WriteLine("Server started. Waiting...")

        AcceptLoopAsync(listener, cts.Token)

        Console.WriteLine("Press ENTER to stop server.")
        Console.ReadLine()

        cts.Cancel()
        listener.Close()
        Console.WriteLine("Server stopped.")

    End Sub

    Private Async Sub AcceptLoopAsync(listener As Socket, token As Threading.CancellationToken)

        While Not token.IsCancellationRequested
            Dim handler As Socket = Await listener.AcceptAsync()
            Console.WriteLine("Client connected.")

            HandleClientAsync(handler).Wait()
        End While

    End Sub

    Private Async Function HandleClientAsync(handler As Socket) As Task

        Try
            Dim buffer(1023) As Byte
            Dim segment As New ArraySegment(Of Byte)(buffer)

            While True
                Dim received = Await handler.ReceiveAsync(segment, SocketFlags.None)
                If received = 0 Then Exit While

                Dim message = Encoding.UTF8.GetString(Buffer, 0, received)

                If message.Contains("<|EOM|>") Then
                    Console.WriteLine("Received: " & message.Replace("<|EOM|>", ""))

                    Dim ack = Encoding.UTF8.GetBytes("<|ACK|>")
                    Await handler.SendAsync(New ArraySegment(Of Byte)(ack), SocketFlags.None)
                    Exit While
                End If
            End While

        Catch ex As Exception
            Console.WriteLine("Error: " & ex.Message)

        Finally
            Try
                handler.Shutdown(SocketShutdown.Both)
            Catch
            End Try

            handler.Close()
            Console.WriteLine("Client disconnected.")
        End Try

    End Function

End Module
