import http.server
import socketserver
import webbrowser

def main():
    print("Hello from webcam-workout-tracker!")
    PORT = 8080
    Handler = http.server.SimpleHTTPRequestHandler

    with socketserver.TCPServer(("", PORT), Handler) as httpd:
        url = f"http://localhost:{PORT}/bicep-tracker.html"
        print(f"Serving HTTP server at port {PORT}")
        webbrowser.open(url)
        httpd.serve_forever()


if __name__ == "__main__":
    main()
