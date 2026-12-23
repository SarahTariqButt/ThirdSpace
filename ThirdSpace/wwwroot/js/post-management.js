// POST OWNER MANAGEMENT (EDIT / DELETE) FOR HOME, EXPLORE AND COMMUNITIES
(function () {
    "use strict";

    if (window.__thirdSpacePostManagementReady) {
        return;
    }
    window.__thirdSpacePostManagementReady = true;

    function submitPostForm(form, errorElement, submitButton) {
        if (submitButton) submitButton.disabled = true;
        if (errorElement) errorElement.classList.add("d-none");

        return fetch(form.action, {
            method: "POST",
            body: new FormData(form),
            credentials: "same-origin",
            headers: {
                "X-Requested-With": "XMLHttpRequest"
            }
        }).then(async function (response) {
            var data = null;

            try {
                data = await response.json();
            } catch (e) {
                data = null;
            }

            if (!response.ok || !data || !data.success) {
                var message = (data && data.message)
                    ? data.message
                    : response.status === 403 || response.status === 401
                        ? "You are not authorized to modify this post."
                        : response.status === 404
                            ? "This post no longer exists."
                            : "Unable to update this post. Please try again.";

                if (errorElement) {
                    errorElement.textContent = message;
                    errorElement.classList.remove("d-none");
                }

                return null;
            }

            return data;
        }).catch(function () {
            if (errorElement) {
                errorElement.textContent =
                    "Unable to reach the server. Please try again.";
                errorElement.classList.remove("d-none");
            }
            return null;
        }).finally(function () {
            if (submitButton) submitButton.disabled = false;
        });
    }

    function closeModal(modalElement) {
        if (!modalElement || !window.bootstrap) return;
        var instance = window.bootstrap.Modal.getInstance(modalElement);
        if (instance) instance.hide();
    }

    function showEmptyStateIfNeeded() {
        ["homeFeedEmpty", "exploreFeedEmpty", "communityPostsEmpty"]
            .forEach(function (id) {
                var empty = document.getElementById(id);
                if (!empty) return;

                var hasPosts = document.querySelector(
                    ".post-card, .community-post-card"
                ) !== null;

                empty.classList.toggle("d-none", hasPosts);
            });
    }

    function removePostCard(id) {
        var card = document.querySelector(
            '[data-post-id="' + CSS.escape(String(id)) + '"].post-card, ' +
            '[data-post-id="' + CSS.escape(String(id)) + '"].community-post-card'
        );

        if (!card) return;

        // EXPLORE WRAPS CARDS IN A GRID COLUMN
        var wrapper = card.parentElement &&
                      card.parentElement.classList.contains("col")
            ? card.parentElement
            : card;

        wrapper.remove();
        showEmptyStateIfNeeded();
    }

    function formatPostTimes() {
        document.querySelectorAll(".post-time").forEach(function (element) {
            var date = new Date(element.getAttribute("datetime"));

            if (!Number.isNaN(date.getTime())) {
                element.textContent = date.toLocaleString("en-GB", {
                    day: "2-digit",
                    month: "short",
                    year: "numeric",
                    hour: "2-digit",
                    minute: "2-digit",
                    hour12: true
                });
            }
        });
    }

    formatPostTimes();


    // ------------------------------------------------------------------
    // HOME / EXPLORE POSTS
    // ------------------------------------------------------------------

    var editModal = document.getElementById("editPostModal");
    var deleteModal = document.getElementById("deletePostModal");

    if (editModal) {
        var editForm = document.getElementById("editPostForm");
        var editId = document.getElementById("editPostId");
        var editContent = document.getElementById("editPostContent");
        var editError = document.getElementById("editPostError");
        var editSubmit = document.getElementById("editPostSubmit");

        var existingImageWrapper =
            document.getElementById("editPostExistingImageWrapper");
        var existingImage =
            document.getElementById("editPostExistingImage");
        var removeImageCheckbox =
            document.getElementById("editPostRemoveImage");
        var imageInput =
            document.getElementById("editPostImage");
        var newImagePreview =
            document.getElementById("editPostNewImagePreview");

        var previewUrl = null;

        function clearNewPreview() {
            if (previewUrl) {
                URL.revokeObjectURL(previewUrl);
                previewUrl = null;
            }
            newImagePreview.classList.add("d-none");
            newImagePreview.removeAttribute("src");
        }

        editModal.addEventListener("show.bs.modal", function (event) {
            var trigger = event.relatedTarget;
            if (!trigger) return;

            clearNewPreview();

            editId.value = trigger.dataset.postId || "";
            editContent.value = trigger.dataset.postContent || "";
            imageInput.value = "";
            removeImageCheckbox.checked = false;
            editError.classList.add("d-none");

            var image = trigger.dataset.postImage || "";

            if (image) {
                existingImage.src = image;
                existingImage.classList.remove("d-none");
                existingImageWrapper.classList.remove("d-none");
            }
            else {
                existingImage.removeAttribute("src");
                existingImageWrapper.classList.add("d-none");
            }
        });

        editModal.addEventListener("hidden.bs.modal", clearNewPreview);

        removeImageCheckbox.addEventListener("change", function () {
            if (this.checked) {
                imageInput.value = "";
                clearNewPreview();
                existingImage.classList.add("d-none");
            }
            else {
                existingImage.classList.remove("d-none");
            }
        });

        imageInput.addEventListener("change", function () {
            clearNewPreview();

            var file = this.files[0];
            if (!file) {
                if (editId.value &&
                    existingImageWrapper.classList.contains("d-none") === false) {
                    existingImage.classList.remove("d-none");
                }
                return;
            }

            if (file.size > 5 * 1024 * 1024) {
                editError.textContent = "Image cannot exceed 5 MB.";
                editError.classList.remove("d-none");
                this.value = "";
                return;
            }

            removeImageCheckbox.checked = false;
            existingImage.classList.add("d-none");
            editError.classList.add("d-none");

            previewUrl = URL.createObjectURL(file);
            newImagePreview.src = previewUrl;
            newImagePreview.classList.remove("d-none");
        });

        editForm.addEventListener("submit", function (event) {
            event.preventDefault();

            if (!editContent.value.trim() &&
                !imageInput.files.length &&
                !removeImageCheckbox.checked &&
                existingImageWrapper.classList.contains("d-none")) {
                editError.textContent =
                    "Please write something or select an image.";
                editError.classList.remove("d-none");
                return;
            }

            submitPostForm(editForm, editError, editSubmit)
                .then(function (data) {
                    if (!data) return;

                    var card = document.querySelector(
                        'article.post-card[data-post-id="' +
                        CSS.escape(String(data.id)) + '"]'
                    );

                    if (card) {
                        var body = card.querySelector(".post-body");
                        var contentElement =
                            card.querySelector(".post-content");
                        var imageContainer =
                            card.querySelector(".post-image-container");

                        if (data.content && data.content.trim()) {
                            if (!contentElement) {
                                contentElement =
                                    document.createElement("p");
                                contentElement.className = "post-content";
                                body.insertBefore(
                                    contentElement,
                                    imageContainer
                                );
                            }
                            contentElement.textContent =
                                data.content.trim();
                        }
                        else if (contentElement) {
                            contentElement.remove();
                        }

                        if (data.imagePath) {
                            var img = imageContainer
                                ? imageContainer.querySelector("img")
                                : null;

                            if (!imageContainer) {
                                imageContainer =
                                    document.createElement("div");
                                imageContainer.className =
                                    "post-image-container";
                                body.appendChild(imageContainer);
                            }

                            if (!img) {
                                img = document.createElement("img");
                                img.className = "post-image";
                                img.loading = "lazy";
                                img.alt = "Post image";
                                img.onerror = function () {
                                    var container =
                                        this.closest(
                                            ".post-image-container"
                                        );
                                    var article =
                                        this.closest(".post-card");
                                    if (container) container.remove();
                                    if (article &&
                                        !article.querySelector(
                                            ".post-content"
                                        ) &&
                                        !article.querySelector(
                                            ".post-image-container"
                                        )) {
                                        article.remove();
                                        showEmptyStateIfNeeded();
                                    }
                                };
                                imageContainer.appendChild(img);
                            }

                            img.src = data.imagePath;
                        }
                        else if (imageContainer) {
                            imageContainer.remove();
                        }
                    }

                    closeModal(editModal);
                });
        });
    }

    if (deleteModal) {
        var deleteForm = document.getElementById("deletePostForm");
        var deleteId = document.getElementById("deletePostId");
        var deleteError = document.getElementById("deletePostError");
        var deleteSubmit = document.getElementById("deletePostSubmit");

        deleteModal.addEventListener("show.bs.modal", function (event) {
            var trigger = event.relatedTarget;
            if (!trigger) return;

            deleteId.value = trigger.dataset.postId || "";
            deleteError.classList.add("d-none");
        });

        deleteForm.addEventListener("submit", function (event) {
            event.preventDefault();

            submitPostForm(deleteForm, deleteError, deleteSubmit)
                .then(function (data) {
                    if (!data) return;

                    removePostCard(data.id);
                    closeModal(deleteModal);
                });
        });
    }


    // ------------------------------------------------------------------
    // COMMUNITY POSTS
    // ------------------------------------------------------------------

    var editCommunityModal =
        document.getElementById("editCommunityPostModal");
    var deleteCommunityModal =
        document.getElementById("deleteCommunityPostModal");

    if (editCommunityModal) {
        var editCommunityForm =
            document.getElementById("editCommunityPostForm");
        var editCommunityId =
            document.getElementById("editCommunityPostId");
        var editCommunityTitle =
            document.getElementById("editCommunityPostTitle");
        var editCommunityBody =
            document.getElementById("editCommunityPostBody");
        var editCommunityError =
            document.getElementById("editCommunityPostError");
        var editCommunitySubmit =
            document.getElementById("editCommunityPostSubmit");

        editCommunityModal.addEventListener(
            "show.bs.modal",
            function (event) {
                var trigger = event.relatedTarget;
                if (!trigger) return;

                editCommunityId.value =
                    trigger.dataset.postId || "";
                editCommunityTitle.value =
                    trigger.dataset.postTitle || "";
                editCommunityBody.value =
                    trigger.dataset.postBody || "";
                editCommunityError.classList.add("d-none");
            }
        );

        editCommunityForm.addEventListener(
            "submit",
            function (event) {
                event.preventDefault();

                submitPostForm(
                    editCommunityForm,
                    editCommunityError,
                    editCommunitySubmit
                ).then(function (data) {
                    if (!data) return;

                    var card = document.querySelector(
                        'article.community-post-card[data-post-id="' +
                        CSS.escape(String(data.id)) + '"]'
                    );

                    if (card) {
                        var title =
                            card.querySelector(
                                ".community-post-title"
                            );
                        var body =
                            card.querySelector(
                                ".community-post-body"
                            );

                        if (title) title.textContent = data.title;

                        if (data.body && data.body.trim()) {
                            if (!body) {
                                body =
                                    document.createElement("p");
                                body.className =
                                    "text-secondary mb-0 community-post-body";
                                body.style.whiteSpace = "pre-wrap";
                                body.style.overflowWrap = "anywhere";
                                card.querySelector(".card-body")
                                    .appendChild(body);
                            }
                            body.textContent = data.body.trim();
                        }
                        else if (body) {
                            body.remove();
                        }
                    }

                    closeModal(editCommunityModal);
                });
            }
        );
    }

    if (deleteCommunityModal) {
        var deleteCommunityForm =
            document.getElementById("deleteCommunityPostForm");
        var deleteCommunityId =
            document.getElementById("deleteCommunityPostId");
        var deleteCommunityError =
            document.getElementById("deleteCommunityPostError");
        var deleteCommunitySubmit =
            document.getElementById("deleteCommunityPostSubmit");

        deleteCommunityModal.addEventListener(
            "show.bs.modal",
            function (event) {
                var trigger = event.relatedTarget;
                if (!trigger) return;

                deleteCommunityId.value =
                    trigger.dataset.postId || "";
                deleteCommunityError.classList.add("d-none");
            }
        );

        deleteCommunityForm.addEventListener(
            "submit",
            function (event) {
                event.preventDefault();

                submitPostForm(
                    deleteCommunityForm,
                    deleteCommunityError,
                    deleteCommunitySubmit
                ).then(function (data) {
                    if (!data) return;

                    removePostCard(data.id);
                    closeModal(deleteCommunityModal);
                });
            }
        );
    }
})();
