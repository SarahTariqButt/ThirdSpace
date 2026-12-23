document.addEventListener("click", async function (event) {

    const deleteButton = event.target.closest(".home-delete-post");

    if (!deleteButton) return;

    const article = deleteButton.closest(".post-card");

    if (!article) return;

    const postId = deleteButton.dataset.postId;

    const token = article.querySelector(
        'input[name="__RequestVerificationToken"]'
    )?.value;

    if (!token) {
        alert("Security token missing. Please refresh the page.");
        return;
    }

    if (!confirm("Are you sure you want to delete this post?")) {
        return;
    }

    deleteButton.disabled = true;

    try {

        const body = new URLSearchParams();

        body.append("postId", postId);
        body.append("postType", "home");
        body.append("__RequestVerificationToken", token);

        const response = await fetch("/Home/DeletePost", {

            method: "POST",

            headers: {
                "Content-Type": "application/x-www-form-urlencoded",
                "RequestVerificationToken": token,
                "X-Requested-With": "XMLHttpRequest"
            },

            body: body

        });

        const result = await response.json();

        if (!response.ok || !result.success) {
            throw new Error(
                result.message || "Unable to delete post."
            );
        }

        article.remove();

    }
    catch (error) {

        alert(error.message);

        deleteButton.disabled = false;

    }

});