window.harvQr = {
    render: function (element, text) {
        if (!element || typeof qrcode !== "function") return;
        var qr = qrcode(0, "M");
        qr.addData(text);
        qr.make();
        element.innerHTML = qr.createSvgTag({ cellSize: 4, margin: 2, scalable: false });
    },
    clear: function (element) {
        if (element) element.innerHTML = "";
    }
};
