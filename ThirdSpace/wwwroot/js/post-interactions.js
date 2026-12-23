(function () {
    const cardSelector = ".post-interactions, .home-post-interactions, .post-social";
    const tokenFor = card => card?.querySelector('input[name="__RequestVerificationToken"]')?.value || "";
    const request = async (url, values, token) => {
        const body = new URLSearchParams({ ...values, __RequestVerificationToken: token });
        const response = await fetch(url, {
            method: "POST",
            headers: { "Content-Type": "application/x-www-form-urlencoded", "RequestVerificationToken": token, "X-Requested-With": "XMLHttpRequest" },
            body
        });
        if (response.status === 401 || response.redirected) throw new Error("Your session has expired. Refresh the page and sign in.");
        let data = {};
        try { data = await response.json(); } catch { }
        if (!response.ok || data.success !== true) throw new Error(data.message || (response.status === 403 ? "You are not authorized to perform this action." : "The request could not be completed."));
        return data;
    };
    const updateCounts = (card, data) => {
        const likeCount = card.querySelector(".like-count");
        if (likeCount && data.likeCount !== undefined) likeCount.textContent = data.likeCount;
        const commentCount = card.querySelector(".comment-count");
        if (commentCount && data.count !== undefined) commentCount.textContent = data.count;
        const likeLabel = card.querySelector(".like-label");
        if (likeLabel && data.likeCount !== undefined) likeLabel.textContent = data.likeCount === 1 ? "Like" : "Likes";
        const commentLabel = card.querySelector(".comment-label");
        if (commentLabel && data.count !== undefined) commentLabel.textContent = data.count === 1 ? "Comment" : "Comments";
    };

    const escapeHtml = value => String(value ?? "").replace(/[&<>"']/g, ch => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" }[ch]));
    const openLikers = async button => {
        const modalElement = document.getElementById("postLikersModal");
        const list = document.getElementById("postLikersList");
        const title = document.getElementById("postLikersTitle");
        if (!modalElement || !list || !window.bootstrap) return;
        list.innerHTML = '<div class="p-4 text-secondary text-center">Loading...</div>';
        title.textContent = "People who liked this post";
        bootstrap.Modal.getOrCreateInstance(modalElement).show();
        const url = `/Home/LikedBy?postId=${encodeURIComponent(button.dataset.postId)}&postType=${encodeURIComponent(button.dataset.postType || "home")}`;
        try {
            const response = await fetch(url, { headers: { "X-Requested-With": "XMLHttpRequest" } });
            const data = await response.json();
            if (!response.ok || data.success !== true) throw new Error(data.message || "Could not load likes.");
            const users = data.users || [];
            title.textContent = `Likes (${users.length})`;
            if (!users.length) {
                list.innerHTML = '<div class="p-4 text-secondary text-center">No likes yet.</div>';
                return;
            }
            list.innerHTML = users.map(user => {
                const avatar = user.avatar
                    ? `<img src="${escapeHtml(user.avatar)}" alt="" class="rounded-circle object-fit-cover" width="42" height="42">`
                    : '<span class="rounded-circle bg-secondary d-inline-flex align-items-center justify-content-center" style="width:42px;height:42px"><i class="bi bi-person-fill"></i></span>';
                return `<div class="d-flex align-items-center gap-3 px-3 py-3 border-bottom border-secondary">${avatar}<div class="min-w-0"><div class="fw-semibold text-light">${escapeHtml(user.name)}</div><small class="text-secondary">${escapeHtml(user.likedAt)}</small></div></div>`;
            }).join("");
        } catch (error) {
            list.innerHTML = `<div class="p-4 text-danger">${escapeHtml(error.message)}</div>`;
        }
    };

    const makeCommentMenu = (id) => {
        const dropdown = document.createElement("div"); dropdown.className = "dropdown d-inline-block ms-auto";
        const toggle = document.createElement("button"); toggle.type = "button"; toggle.className = "btn btn-link link-secondary p-0"; toggle.dataset.bsToggle = "dropdown"; toggle.setAttribute("aria-label", "Comment options"); toggle.innerHTML = '<i class="bi bi-three-dots-vertical"></i>';
        const menu = document.createElement("ul"); menu.className = "dropdown-menu dropdown-menu-end";
        const editLi = document.createElement("li"); const edit = document.createElement("button"); edit.type = "button"; edit.className = "dropdown-item edit-comment"; edit.dataset.commentId = id; edit.textContent = "Edit"; editLi.append(edit);
        const delLi = document.createElement("li"); const del = document.createElement("button"); del.type = "button"; del.className = "dropdown-item text-danger delete-comment"; del.dataset.commentId = id; del.textContent = "Delete"; delLi.append(del);
        menu.append(editLi, delLi); dropdown.append(toggle, menu); return dropdown;
    };
    // Keep the menu in the same header row as the comment author.
    const alignCommentMenu = item => {
        const bubble = item.querySelector(".comment-bubble, .bg-secondary.bg-opacity-10.rounded-4");
        const menu = item.querySelector(".edit-comment")?.closest(".dropdown");
        if (!bubble || !menu || bubble.querySelector(".comment-author-row")) return;

        const author = bubble.firstElementChild;
        if (!author) return;
        const oldParent = menu.parentElement;
        const header = document.createElement("div");
        header.className = "comment-author-row d-flex align-items-center justify-content-between gap-2";
        author.classList.add("flex-grow-1", "text-break");
        menu.classList.remove("d-inline-block", "ms-2");
        menu.classList.add("ms-auto", "flex-shrink-0");
        const toggle = menu.querySelector('[data-bs-toggle="dropdown"]');
        if (toggle) {
            toggle.classList.remove("p-0");
            toggle.classList.add("p-1");
            toggle.setAttribute("aria-expanded", "false");
        }
        bubble.prepend(header);
        header.append(author, menu);
        if (oldParent && oldParent !== bubble && oldParent.children.length === 0 &&
            oldParent.classList.contains("mt-1")) oldParent.remove();
    };

    // Existing comments and AJAX-added comments use the same layout.
    document.querySelectorAll(".comment-item").forEach(alignCommentMenu);

    // After editing a comment, restore the specific comments panel.
    if (typeof window !== "undefined" && window.location.hash) {
        const panel = document.getElementById(window.location.hash.slice(1));
        if (panel?.classList.contains("collapse") && panel.closest(cardSelector) && typeof bootstrap !== "undefined") {
            bootstrap.Collapse.getOrCreateInstance(panel, { toggle: false }).show();
        }
    }

    document.addEventListener("click", async event => {
        const likersButton = event.target.closest(".show-likers");
        if (likersButton) {
            event.preventDefault();
            openLikers(likersButton);
            return;
        }

        const like = event.target.closest(".like-button");
        if (like) {
            const card = like.closest(cardSelector); if (!card || like.disabled) return;
            const token = tokenFor(card); if (!token) { alert("Security token missing. Refresh the page."); return; }
            like.disabled = true;
            try {
                const data = await request("/Home/ToggleLike", { postId: card.dataset.postId, postType: card.dataset.postType, }, token);
                like.classList.toggle("liked", data.liked); like.classList.toggle("text-danger", data.liked); like.classList.toggle("text-secondary", !data.liked);
                like.setAttribute("aria-pressed", String(data.liked));
                const icon = like.querySelector("i"); if (icon) icon.className = `bi ${data.liked ? "bi-heart-fill" : "bi-heart"}${icon.classList.contains("me-2") ? " me-2" : ""}`;
                updateCounts(card, { likeCount: data.count });
            } catch (e) { alert(e.message); } finally { like.disabled = false; }
            return;
        }

        const addMenuAction = event.target.closest(".edit-comment, .delete-comment");
        if (addMenuAction) {
            const card = addMenuAction.closest(cardSelector); const item = addMenuAction.closest(".comment-item"); const token = tokenFor(card);
            if (!card || !item || !token || addMenuAction.disabled) return;
            const commentId = addMenuAction.dataset.commentId;
            if (addMenuAction.classList.contains("delete-comment")) {
                if (!confirm("Delete this comment?")) return;
                addMenuAction.disabled = true;
                try {
                    const data = await request("/Home/DeleteComment", { commentId }, token);
                    item.remove(); updateCounts(card, { count: data.count });
                } catch (e) { alert(e.message); addMenuAction.disabled = false; }
            } else {
                const commentsPanel = card.querySelector(".collapse");
                const returnUrl = window.location.pathname + window.location.search +
                    (commentsPanel?.id ? "#" + commentsPanel.id : "");
                window.location.href = `/Home/EditCommentPage?commentId=${encodeURIComponent(commentId)}&returnUrl=${encodeURIComponent(returnUrl)}`;
            }
            return;
        }

        const postAction = event.target.closest(".edit-post, .delete-post");
        if (postAction) {
            const article = postAction.closest("article");
            const card = article?.querySelector(cardSelector);
            const token = tokenFor(card);
            if (!article || !card || !token || postAction.disabled) return;
            const postId = postAction.dataset.postId; const postType = postAction.dataset.postType;
            if (postAction.classList.contains("delete-post")) {
                if (!confirm("Delete this post and its likes/comments? This cannot be undone.")) return;
                postAction.disabled = true;
                try { await request("/Home/DeletePost", { postId, postType }, token); article.remove(); }
                catch (e) { alert(e.message); postAction.disabled = false; }
            } else {
                const returnUrl = window.location.pathname + window.location.search;
                window.location.href = `/Home/EditPostPage?postId=${encodeURIComponent(postId)}&postType=${encodeURIComponent(postType)}&returnUrl=${encodeURIComponent(returnUrl)}`;
            }
        }
    });

    document.addEventListener("submit", async event => {
        const form = event.target.closest(".comment-form"); if (!form) return;
        event.preventDefault();
        const card = form.closest(cardSelector); const input = form.querySelector('input[name="content"]');
        const button = form.querySelector('button[type="submit"]'); const token = tokenFor(card); const content = input?.value.trim();
        if (!card || !token || !content || button?.disabled) return;
        button.disabled = true;
        try {
            const data = await request("/Home/AddComment", { postId: card.dataset.postId, postType: card.dataset.postType, content }, token);
            const isHomeCard = !!card.closest(".post-card");
            const item = document.createElement("div"); item.className = isHomeCard ? "comment-item" : "comment-item d-flex align-items-start gap-2"; item.dataset.commentId = data.id;
            const avatarWrap = document.createElement("div"); avatarWrap.className = isHomeCard ? "comment-avatar" : "flex-shrink-0";
            if (data.avatar) { const img = document.createElement("img"); img.src = data.avatar.startsWith("~/") ? data.avatar.substring(1) : data.avatar; img.alt = data.author || "Profile picture"; img.width = isHomeCard ? 32 : 36; img.height = isHomeCard ? 32 : 36; if (!isHomeCard) img.className = "rounded-circle object-fit-cover"; avatarWrap.append(img); }
            else if (isHomeCard) { avatarWrap.innerHTML = '<i class="bi bi-person-fill"></i>'; }
            else { const fallback = document.createElement("span"); fallback.className = "rounded-circle bg-secondary d-flex align-items-center justify-content-center"; fallback.style.width = "36px"; fallback.style.height = "36px"; fallback.innerHTML = '<i class="bi bi-person-fill"></i>'; avatarWrap.append(fallback); }
            const column = document.createElement("div"); column.className = "flex-grow-1 min-w-0";
            const bubble = document.createElement("div"); bubble.className = isHomeCard ? "comment-bubble" : "bg-secondary bg-opacity-10 rounded-4 px-3 py-2";
            const author = document.createElement("strong"); author.className = isHomeCard ? "" : "small"; author.textContent = data.author;
            const paragraph = document.createElement("p"); if (!isHomeCard) paragraph.className = "small mb-0 text-break"; paragraph.textContent = data.content; bubble.append(author, paragraph);
            const meta = document.createElement("div"); meta.className = "d-flex gap-3 ms-2 mt-1 align-items-center";
            const time = document.createElement("small"); time.className = "text-secondary"; time.textContent = new Date(data.createdAt).toLocaleString();
            meta.append(time, makeCommentMenu(data.id)); column.append(bubble, meta); item.append(avatarWrap, column);
            alignCommentMenu(item);
            card.querySelector(".comments-list")?.append(item); updateCounts(card, { count: data.count }); input.value = "";
        } catch (e) { alert(e.message); } finally { button.disabled = false; }
    });
})();
