window.rotaliaChat = {
    enableEnterToSend: function (textarea, dotNetHelper) {

        if (!textarea) return;

        textarea.addEventListener("keydown", function (event) {

            if (event.key === "Enter" && !event.shiftKey) {

                event.preventDefault();

                dotNetHelper.invokeMethodAsync(
                    "SendFromKeyboard"
                );
            }
        });
    }
};